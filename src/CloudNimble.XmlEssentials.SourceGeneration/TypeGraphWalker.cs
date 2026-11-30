using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// Walks a type's serializable closure and builds <see cref="TypeSpec"/> values.
    /// </summary>
    internal static class TypeGraphWalker
    {

        #region Fields

        /// <summary>
        /// The assembly of the context that is being walked, whose internal members generated code can reach.
        /// </summary>
        /// <remarks>
        /// It is held per thread for the length of one walk, so that it does not have to be passed through every visit.
        /// <see cref="Walk"/> sets it before it visits anything, and every visit is made from there.
        /// </remarks>
        [System.ThreadStatic]
        private static IAssemblySymbol? Home;

        /// <summary>
        /// Whether the type whose members are being bound has something the write fast path cannot write: a member
        /// with its own converter, a member with derived types, mixed content, or extension data. Such a type is
        /// read and written from its metadata only.
        /// </summary>
        [System.ThreadStatic]
        private static bool FastPathBlocked;

        #endregion

        #region Public Methods

        /// <summary>
        /// Builds specs for <paramref name="roots"/> and every nested object they reach.
        /// </summary>
        /// <param name="roots">The [XmlSerializable] types, their property names, and the attributes that list them.</param>
        /// <param name="options">The source-generation options.</param>
        /// <param name="emitSerialization">Whether the write fast path is emitted.</param>
        /// <param name="diagnostics">Diagnostics to report.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <param name="home">The assembly the context is in, whose internal members generated code can reach.</param>
        /// <returns>The type specs.</returns>
        internal static EquatableArray<TypeSpec> Walk(
            List<(ITypeSymbol Type, string PropertyName, Location Listed)> roots,
            OptionsSpec options,
            bool emitSerialization,
            List<Diagnostic> diagnostics,
            KnownSymbols known,
            IAssemblySymbol home)
        {
            Home = home;
            var seen = new HashSet<string>();
            var specs = new List<TypeSpec>();
            foreach (var root in roots)
            {
                // A root that an earlier root already reached was listed as a type the runtime library handles.
                // It is listed again as a root, so that it gets its property on the context.
                var rootName = SymbolHelpers.FullName(SymbolHelpers.UnwrapNullable(root.Type));
                var reached = specs.FindIndex(spec => spec.Kind is TypeSpecKind.RuntimeListed && spec.ClrTypeName == rootName);
                if (reached >= 0)
                {
                    specs.RemoveAt(reached);
                    seen.Remove(rootName);
                }

                Visit(root.Type, root.PropertyName, root.Listed, options, emitSerialization, seen, specs, diagnostics, known);
            }

            NameTypes(roots, specs);
            return new EquatableArray<TypeSpec>(specs.ToArray());
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Gives every type its final property name: a root keeps the name it was listed under, and no two
        /// types share a name.
        /// </summary>
        /// <param name="roots">The types listed on the context, with their property names and the attributes that list them.</param>
        /// <param name="specs">The specs, renamed in place.</param>
        /// <remarks>
        /// The name is the property on the context and part of the names of the generated members. A type reached
        /// before it is visited as a root has the name it was reached under, and two types in different
        /// namespaces, or two closed forms of one generic type, may want the same name. Root names are
        /// settled first; every other type that would repeat a name gets a number.
        /// </remarks>
        internal static void NameTypes(List<(ITypeSymbol Type, string PropertyName, Location Listed)> roots, List<TypeSpec> specs)
        {
            var used = new HashSet<string>(System.StringComparer.Ordinal);
            var isRoot = new HashSet<string>(System.StringComparer.Ordinal);
            foreach (var root in roots)
            {
                var clrName = SymbolHelpers.FullName(SymbolHelpers.UnwrapNullable(root.Type));
                var index = specs.FindIndex(spec => spec.ClrTypeName == clrName);
                if (index < 0 || !isRoot.Add(clrName))
                {
                    continue;
                }

                specs[index] = specs[index] with { PropertyName = root.PropertyName };
                used.Add(root.PropertyName);
            }

            for (var i = 0; i < specs.Count; i++)
            {
                if (isRoot.Contains(specs[i].ClrTypeName))
                {
                    continue;
                }

                var name = specs[i].PropertyName;
                for (var suffix = 2; !used.Add(name); suffix++)
                {
                    name = specs[i].PropertyName + suffix.ToString(System.Globalization.CultureInfo.InvariantCulture);
                }

                specs[i] = specs[i] with { PropertyName = name };
            }
        }

        /// <summary>
        /// Returns whether <paramref name="type"/> is not a closed type: an unbound generic type, a type
        /// parameter, a type the compiler could not resolve, or a type built from one of those.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <returns><see langword="true"/> when nothing can be generated for the type.</returns>
        internal static bool IsOpen(ITypeSymbol type)
        {
            if (type.TypeKind is TypeKind.TypeParameter or TypeKind.Error)
            {
                return true;
            }

            if (type is IArrayTypeSymbol array)
            {
                return IsOpen(array.ElementType);
            }

            if (type is not INamedTypeSymbol named)
            {
                return false;
            }

            if (named.IsUnboundGenericType)
            {
                return true;
            }

            foreach (var argument in named.TypeArguments)
            {
                if (IsOpen(argument))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Returns the default property name of a type: its name, followed by the names of its type
        /// arguments, or by <c>Array</c> for an array.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <returns>The name, such as <c>Order</c>, <c>PairInt32String</c>, or <c>OrderArray</c>.</returns>
        internal static string PropertyNameOf(ITypeSymbol type)
        {
            if (type is IArrayTypeSymbol array)
            {
                return PropertyNameOf(array.ElementType) + "Array";
            }

            if (type is not INamedTypeSymbol { IsGenericType: true } generic)
            {
                return type.Name;
            }

            var builder = new System.Text.StringBuilder(generic.Name);
            foreach (var argument in generic.TypeArguments)
            {
                builder.Append(PropertyNameOf(argument));
            }

            return builder.ToString();
        }

        /// <summary>
        /// Visits <paramref name="type"/> if it has not been seen.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <param name="propertyName">The type-info property name.</param>
        /// <param name="reachedAt">Where the type is listed or used, which is where it is reported when nothing can be generated for it.</param>
        /// <param name="options">The options.</param>
        /// <param name="emitSerialization">Whether the write fast path is emitted.</param>
        /// <param name="seen">Visited CLR type names.</param>
        /// <param name="specs">The specs.</param>
        /// <param name="diagnostics">Diagnostics to report.</param>
        /// <param name="known">The known types of the compilation.</param>
        internal static void Visit(
            ITypeSymbol type,
            string propertyName,
            Location reachedAt,
            OptionsSpec options,
            bool emitSerialization,
            HashSet<string> seen,
            List<TypeSpec> specs,
            List<Diagnostic> diagnostics,
            KnownSymbols known)
        {
            type = SymbolHelpers.UnwrapNullable(type);
            var clrName = SymbolHelpers.FullName(type);
            if (!seen.Add(clrName))
            {
                return;
            }

            // A type built from one that no generated code can name, such as int*[], is reported by that type and
            // nothing is generated for it.
            if (FindUnsupported(type) is { } unsupported)
            {
                diagnostics.Add(Diagnostic.Create(XmlDiagnosticDescriptors.UnsupportedType, reachedAt, unsupported.ToDisplayString()));
                return;
            }

            // The language refuses an unbound generic type as a type argument, and the compiler still hands the
            // generator the attribute. Nothing is generated from a type that is not closed.
            if (IsOpen(type))
            {
                diagnostics.Add(Diagnostic.Create(XmlDiagnosticDescriptors.UnsupportedType, reachedAt, type.ToDisplayString()));
                return;
            }

            // A type with derived types is read and written from its metadata, never by the write fast path.
            var declaresDerived = DeclaresDerivedTypes(type, known);

            if (SymbolHelpers.GetAttribute(type, known.BclXmlIncludeAttribute) is not null
                || (SymbolHelpers.GetAttribute(type, known.IncludeAttribute) is not null && type.TypeKind is TypeKind.Class or TypeKind.Interface or TypeKind.Struct))
            {
                // The attribute is on the type, so that is where it is reported.
                diagnostics.Add(Diagnostic.Create(XmlDiagnosticDescriptors.UseXmlDerivedType, SymbolHelpers.LocationOf(type), type.ToDisplayString()));
            }

            var kind = KindOf(type, known);
            IMethodSymbol? constructor = null;
            FastPathBlocked = false;
            var members = kind is TypeSpecKind.Object && type is INamedTypeSymbol objectType
                ? BindMembers(objectType, options, diagnostics, known, out constructor)
                : new EquatableArray<MemberSpec>([]);

            var blocked = FastPathBlocked || declaresDerived;

            // The metadata describes the type as it is declared. The runtime library applies the options to it.
            // Home is set by Walk, which every visit comes from.
            ObjectMetadata? metadata = kind is TypeSpecKind.Object && type is INamedTypeSymbol described
                ? MetadataBuilder.Build(described, constructor, Home!, known)
                : null;

            // The type was unwrapped above, so a value type here is never Nullable<T>: only a reference is nillable.
            var (factory, factoryArguments) = RuntimeFactory(type.WithNullableAnnotation(NullableAnnotation.NotAnnotated), known);
            specs.Add(new TypeSpec(clrName, propertyName, kind, type.IsValueType, !type.IsValueType, emitSerialization && kind is TypeSpecKind.Object && !blocked, members)
            {
                Factory = factory,
                FactoryArguments = factoryArguments,
                Metadata = metadata,
                FastPath = kind is TypeSpecKind.Object && !blocked,
            });

            if (kind is TypeSpecKind.Collection)
            {
                // A collection or a dictionary listed on the context is read and written by the runtime, which
                // asks the context for the types it holds. They are listed too, so that it has an answer.
                VisitReachable(type, reachedAt, options, emitSerialization, seen, specs, diagnostics, known);
            }

            // A derived type named on the type is read and written through the context too, so it is listed.
            VisitNamedTypes(type, options, emitSerialization, seen, specs, diagnostics, known);

            if (kind is TypeSpecKind.Object && type is INamedTypeSymbol declaring)
            {
                // Inherited members are serialized too, so their types are reachable as well.
                for (INamedTypeSymbol? current = declaring; current is not null && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
                {
                    foreach (var member in current.GetMembers())
                    {
                        ITypeSymbol? nested = member switch
                        {
                            IPropertySymbol property => property.Type,
                            IFieldSymbol field => field.Type,
                            _ => null,
                        };
                        if (nested is null || member.IsStatic || member.IsImplicitlyDeclared || IsUnsupported(nested))
                        {
                            continue;
                        }

                        VisitReachable(nested, SymbolHelpers.LocationOf(member), options, emitSerialization, seen, specs, diagnostics, known);
                        VisitNamedTypes(member, options, emitSerialization, seen, specs, diagnostics, known);

                        // The runtime library reads the text of mixed content as XmlMixedText, which lives beside the
                        // attribute, and asks the context for its type info.
                        if (SymbolHelpers.GetAttribute(member, known.MixedAttribute) is not null && known.MixedText is { } mixedText)
                        {
                            VisitReachable(mixedText, SymbolHelpers.LocationOf(member), options, emitSerialization, seen, specs, diagnostics, known);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Visits the types that the attributes on a type or a member name: a derived type, a typed element choice,
        /// and a typed array item.
        /// </summary>
        /// <param name="symbol">A type, a property, or a field.</param>
        /// <param name="options">The options.</param>
        /// <param name="emitSerialization">Whether the write fast path is emitted.</param>
        /// <param name="seen">Visited CLR type names.</param>
        /// <param name="specs">The specs.</param>
        /// <param name="diagnostics">Diagnostics to report.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <remarks>
        /// The runtime library asks the context for the type info of each of these when it binds the type, so a
        /// context that left one out would have no answer.
        /// </remarks>
        internal static void VisitNamedTypes(ISymbol symbol, OptionsSpec options, bool emitSerialization, HashSet<string> seen, List<TypeSpec> specs, List<Diagnostic> diagnostics, KnownSymbols known)
        {
            foreach (var attribute in symbol.GetAttributes())
            {
                // Each of the generic attributes names one type, its type argument.
                if (SymbolHelpers.Is(attribute, known.DerivedTypeAttributeOfT)
                    || SymbolHelpers.Is(attribute, known.ElementAttributeOfT)
                    || SymbolHelpers.Is(attribute, known.ArrayItemAttributeOfT))
                {
                    VisitReachable(attribute.AttributeClass!.TypeArguments[0], SymbolHelpers.LocationOf(symbol), options, emitSerialization, seen, specs, diagnostics, known);
                }
            }

            // The derived types of a closed type are inferred when the options or the type ask for it, which is
            // only known when the context runs, so the context lists them whenever the type is closed.
            if (symbol is INamedTypeSymbol closedType)
            {
                var inferred = new List<ITypeSymbol>();
                AddClosedDerivedTypes(closedType, inferred);
                foreach (var derived in inferred)
                {
                    VisitReachable(derived, SymbolHelpers.LocationOf(derived), options, emitSerialization, seen, specs, diagnostics, known);
                }
            }
        }

        /// <summary>
        /// Returns the types the compiler lists as derived from a closed type, or null when <paramref name="symbol"/> is not a closed type.
        /// </summary>
        /// <param name="symbol">A type or a member.</param>
        /// <returns>
        /// The derived types as they are declared: a generic one without type arguments. The list is empty for a
        /// closed type nothing derives from.
        /// </returns>
        /// <remarks>
        /// The compiler answers for a closed type of the source and of a referenced assembly alike, through
        /// <see cref="ITypeSymbol.IsClosed"/> and <see cref="ITypeSymbol.GetClosedDerivedTypeInfo"/>. The derived
        /// types it gives are those <c>IsClosedTypeAttribute.DerivedTypes</c> lists at run time, which is what the
        /// reflection resolver reads. The compiler does not return that attribute from
        /// <see cref="ISymbol.GetAttributes"/>, so it cannot be read from there.
        /// <para>
        /// Before .NET 11 the base library has no <c>IsClosedTypeAttribute</c>. A program may declare one so that
        /// the compiler accepts <see langword="closed"/>, but the runtime library built for that .NET infers no
        /// derived types, so the type is not treated as closed here either, and the generated context does what
        /// the reflection resolver does.
        /// </para>
        /// </remarks>
        internal static List<INamedTypeSymbol>? ClosedDerivedTypes(ISymbol symbol)
        {
            if (symbol is not INamedTypeSymbol { IsClosed: true } type || !BaseLibraryHasClosedTypes(type))
            {
                return null;
            }

            var listed = new List<INamedTypeSymbol>();
            foreach (var derived in type.OriginalDefinition.GetClosedDerivedTypeInfo(default).ClosedDerivedTypes)
            {
                // A generic derived type is given constructed over the type parameters of the closed type. It is
                // listed as declared, and given the arguments of the closed type where it is used.
                listed.Add(derived.OriginalDefinition);
            }

            return listed;
        }

        /// <summary>
        /// Returns whether the base library the program is built against defines the attribute the compiler writes
        /// on a closed type, which it does from .NET 11.
        /// </summary>
        /// <param name="type">A closed type.</param>
        /// <returns><see langword="true"/> when <see cref="object"/> comes from a base library that has <c>IsClosedTypeAttribute</c>.</returns>
        internal static bool BaseLibraryHasClosedTypes(INamedTypeSymbol type)
        {
            var root = type;
            while (root.BaseType is { } baseType)
            {
                root = baseType;
            }

            return root.ContainingAssembly.GetTypeByMetadataName("System.Runtime.CompilerServices.IsClosedTypeAttribute") is not null;
        }

        /// <summary>
        /// Returns a derived type of a closed type with the type arguments it has for that closed type.
        /// </summary>
        /// <param name="closedType">The closed type, with its type arguments.</param>
        /// <param name="listed">A derived type as <see cref="ClosedDerivedTypes"/> lists it: as it is declared.</param>
        /// <param name="isGeneric">When this method returns, whether the derived type was given the type arguments of <paramref name="closedType"/>.</param>
        /// <returns>The derived type, or null when it is not a derived type of <paramref name="closedType"/> with these arguments.</returns>
        internal static INamedTypeSymbol? ConstructClosedDerived(INamedTypeSymbol closedType, INamedTypeSymbol listed, out bool isGeneric)
        {
            var derived = listed;

            // ClosedDerivedTypes gives each type as its OriginalDefinition, so a generic one is its definition, never unbound.
            isGeneric = derived.IsGenericType;
            if (isGeneric)
            {
                if (derived.Arity != closedType.TypeArguments.Length)
                {
                    return null;
                }

                derived = derived.Construct([.. closedType.TypeArguments]);
            }

            return DerivesFrom(derived, closedType) ? derived : null;
        }

        /// <summary>
        /// Adds the generic derived types of a closed type, each with the closed type it derives from.
        /// </summary>
        /// <param name="closedType">A type that may be closed.</param>
        /// <param name="pairs">The list the pairs are added to: the closed type and the derived type, both with their type arguments.</param>
        /// <remarks>
        /// The runtime library cannot give a generic type its arguments under Native AOT, so the generated
        /// metadata names each constructed type. A derived type that is closed itself is followed, as
        /// <see cref="AddClosedDerivedTypes"/> follows it.
        /// </remarks>
        internal static void AddClosedDerivedPairs(INamedTypeSymbol closedType, List<(string Closed, string Derived)> pairs)
        {
            if (ClosedDerivedTypes(closedType) is not { } listedTypes)
            {
                return;
            }

            foreach (var listed in listedTypes)
            {
                if (ConstructClosedDerived(closedType, listed, out var isGeneric) is not { } derived)
                {
                    continue;
                }

                if (isGeneric)
                {
                    pairs.Add((SymbolHelpers.FullName(closedType), SymbolHelpers.FullName(derived)));
                }

                AddClosedDerivedPairs(derived, pairs);
            }
        }

        /// <summary>
        /// Adds the derived types of a closed type that an instance can have.
        /// </summary>
        /// <param name="closedType">A type that may be closed.</param>
        /// <param name="found">The list the types are added to.</param>
        /// <remarks>
        /// A derived type that is closed itself cannot be created, so its own derived types are added in its
        /// place. A generic derived type is a derived type of <paramref name="closedType"/> when it takes the same
        /// type arguments, so it is given them.
        /// </remarks>
        internal static void AddClosedDerivedTypes(INamedTypeSymbol closedType, List<ITypeSymbol> found)
        {
            if (ClosedDerivedTypes(closedType) is not { } listedTypes)
            {
                return;
            }

            foreach (var listed in listedTypes)
            {
                if (ConstructClosedDerived(closedType, listed, out _) is not { } derived)
                {
                    continue;
                }

                if (ClosedDerivedTypes(derived) is not null)
                {
                    AddClosedDerivedTypes(derived, found);
                }
                else
                {
                    found.Add(derived);
                }
            }
        }

        /// <summary>
        /// Returns whether <paramref name="type"/> has <paramref name="baseType"/> among its base types.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <param name="baseType">The base type to look for.</param>
        /// <returns><see langword="true"/> when the type derives from the base type.</returns>
        internal static bool DerivesFrom(INamedTypeSymbol type, INamedTypeSymbol baseType)
        {
            for (var current = type.BaseType; current is not null; current = current.BaseType)
            {
                if (SymbolEqualityComparer.Default.Equals(current, baseType))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Visits the object types a member's value can hold: the type itself, or the types inside a
        /// collection or a dictionary, at any depth.
        /// </summary>
        /// <param name="type">The member type.</param>
        /// <param name="reachedAt">The member, type, or listing that reaches the type, which is where a type it holds that cannot be serialized is reported.</param>
        /// <param name="options">The options.</param>
        /// <param name="emitSerialization">Whether the write fast path is emitted.</param>
        /// <param name="seen">Visited CLR type names.</param>
        /// <param name="specs">The specs.</param>
        /// <param name="diagnostics">Diagnostics to report.</param>
        /// <param name="known">The known types of the compilation.</param>
        internal static void VisitReachable(
            ITypeSymbol type,
            Location reachedAt,
            OptionsSpec options,
            bool emitSerialization,
            HashSet<string> seen,
            List<TypeSpec> specs,
            List<Diagnostic> diagnostics,
            KnownSymbols known)
        {
            // The nullable form of an enumeration or a struct has a converter of its own, which wraps the
            // one for the value. The built-in scalars have theirs ready-made.
            if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
            {
                var underlying = nullable.TypeArguments[0];
                if (!IsUnsupported(underlying) && (underlying.TypeKind is TypeKind.Enum || !SymbolHelpers.IsScalar(underlying)))
                {
                    AddRuntimeType(type, (TypeInfoFactory.Nullable, new EquatableArray<string>([SymbolHelpers.FullName(underlying)])), seen, specs);
                }
            }

            type = SymbolHelpers.UnwrapNullable(type).WithNullableAnnotation(NullableAnnotation.NotAnnotated);
            if (FindUnsupported(type) is { } unsupported)
            {
                // A member of such a type is reported where it is bound; what a collection or a dictionary holds,
                // and a type built from one no generated code can name, is reported here, once, at the first
                // member or listing that reaches it. Nothing is listed for the type that holds it.
                if (seen.Add(SymbolHelpers.FullName(unsupported)))
                {
                    diagnostics.Add(Diagnostic.Create(XmlDiagnosticDescriptors.UnsupportedType, reachedAt, unsupported.ToDisplayString()));
                }

                return;
            }

            if (TryDictionaryTypes(type, known, out var keyType, out var valueType))
            {
                VisitReachable(keyType, reachedAt, options, emitSerialization, seen, specs, diagnostics, known);
                VisitReachable(valueType, reachedAt, options, emitSerialization, seen, specs, diagnostics, known);
                AddRuntimeType(type, RuntimeFactory(type, known), seen, specs);
                return;
            }

            if (TryCollectionElement(type, known, out var element))
            {
                VisitReachable(element, reachedAt, options, emitSerialization, seen, specs, diagnostics, known);
                AddRuntimeType(type, RuntimeFactory(type, known), seen, specs);
                return;
            }

            var kind = KindOf(type, known);
            if (kind is TypeSpecKind.Enumeration)
            {
                AddRuntimeType(type, RuntimeFactory(type, known), seen, specs);
            }
            else if (kind is TypeSpecKind.Object)
            {
                Visit(type, PropertyNameOf(type), reachedAt, options, emitSerialization, seen, specs, diagnostics, known);
            }
        }

        /// <summary>
        /// Lists a type that the runtime library reads and writes, with the expression that creates its type
        /// info, so that the context answers for it without reflection.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <param name="factory">How the type info is created, and the type arguments that takes.</param>
        /// <param name="seen">Visited CLR type names.</param>
        /// <param name="specs">The specs.</param>
        /// <remarks>
        /// Such a type gets no property on the context. It is found through <c>GetTypeInfo</c>, which is how the
        /// write fast path and the runtime library ask for the type of a member, an item, or a value.
        /// </remarks>
        internal static void AddRuntimeType(ITypeSymbol type, (TypeInfoFactory Factory, EquatableArray<string> Arguments) factory, HashSet<string> seen, List<TypeSpec> specs)
        {
            var clrName = SymbolHelpers.FullName(type);
            if (!seen.Add(clrName))
            {
                return;
            }

            specs.Add(new TypeSpec(clrName, RuntimeName(clrName), TypeSpecKind.RuntimeListed, type.IsValueType, true, false, new EquatableArray<MemberSpec>([]))
            {
                Factory = factory.Factory,
                FactoryArguments = factory.Arguments,
            });
        }

        /// <summary>
        /// Makes the name of the private member that holds the type info of a type the context does not list as a root.
        /// </summary>
        /// <param name="clrName">The fully qualified type name.</param>
        /// <returns>An identifier that is the same for the same type in every build, and differs between types.</returns>
        internal static string RuntimeName(string clrName)
        {
            var builder = new System.Text.StringBuilder("__Runtime_");
            var hash = 2166136261u;
            foreach (var character in clrName)
            {
                builder.Append(char.IsLetterOrDigit(character) ? character : '_');
                hash = (hash ^ character) * 16777619u;
            }

            return builder.Append('_').Append(hash.ToString("x8", System.Globalization.CultureInfo.InvariantCulture)).ToString();
        }

        /// <summary>
        /// Returns how the type info of a dictionary, a collection, or an enumeration is created, with every type
        /// argument named, so that no generic type is closed at run time.
        /// </summary>
        /// <param name="type">The type, with no nullable annotation.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns>The factory and its type arguments; <see cref="TypeInfoFactory.BuiltIn"/> for any other kind of type.</returns>
        internal static (TypeInfoFactory Factory, EquatableArray<string> Arguments) RuntimeFactory(ITypeSymbol type, KnownSymbols known)
        {
            if (TryDictionaryTypes(type, known, out var keyType, out var valueType))
            {
                return (TypeInfoFactory.Dictionary, new EquatableArray<string>([SymbolHelpers.FullName(keyType), SymbolHelpers.FullName(valueType)]));
            }

            if (TryCollectionElement(type, known, out var element))
            {
                // An array has its own entry point: the one for other collection types keeps their
                // constructors and methods for the trimmer, and an array's include ones Native AOT refuses.
                return (type is IArrayTypeSymbol ? TypeInfoFactory.Array : TypeInfoFactory.Collection, new EquatableArray<string>([SymbolHelpers.FullName(element)]));
            }

            return (type.TypeKind is TypeKind.Enum && KindOf(type, known) is TypeSpecKind.Enumeration ? TypeInfoFactory.Enumeration : TypeInfoFactory.BuiltIn, new EquatableArray<string>([]));
        }

        /// <summary>
        /// Returns whether <paramref name="type"/> is read and written by the runtime library whatever a
        /// context lists: <see cref="object"/>, the types that hold XML, and a type with its own converter.
        /// </summary>
        /// <param name="type">The type, with <c>Nullable&lt;T&gt;</c> removed.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns><see langword="true"/> when nothing is generated for the type and none of its members are walked.</returns>
        internal static bool IsRuntimeType(ITypeSymbol type, KnownSymbols known)
        {
            // dynamic is object at run time, and is read and written as object is.
            return type.SpecialType is SpecialType.System_Object
                || type.TypeKind is TypeKind.Dynamic
                || KnownSymbols.IsOneOf(type, known.RuntimeTypes)
                || SymbolHelpers.GetAttribute(type, known.ConverterAttribute) is not null;
        }

        /// <summary>
        /// Returns whether <paramref name="type"/> is a dictionary, and its key and value types.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <param name="keyType">The key type.</param>
        /// <param name="valueType">The value type.</param>
        /// <returns><see langword="true"/> for a type that is or implements <c>IDictionary&lt;TKey, TValue&gt;</c> or <c>IReadOnlyDictionary&lt;TKey, TValue&gt;</c>.</returns>
        internal static bool TryDictionaryTypes(ITypeSymbol type, KnownSymbols known, out ITypeSymbol keyType, out ITypeSymbol valueType)
        {
            keyType = type;
            valueType = type;
            if (type is not INamedTypeSymbol named)
            {
                return false;
            }

            if (IsDictionaryInterface(named, known))
            {
                keyType = named.TypeArguments[0];
                valueType = named.TypeArguments[1];
                return true;
            }

            foreach (var implemented in named.AllInterfaces)
            {
                if (IsDictionaryInterface(implemented, known))
                {
                    keyType = implemented.TypeArguments[0];
                    valueType = implemented.TypeArguments[1];
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Returns whether <paramref name="type"/> is one of the two generic dictionary interfaces.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns><see langword="true"/> for <c>IDictionary&lt;TKey, TValue&gt;</c> and <c>IReadOnlyDictionary&lt;TKey, TValue&gt;</c>.</returns>
        internal static bool IsDictionaryInterface(INamedTypeSymbol type, KnownSymbols known)
        {
            return KnownSymbols.IsDefinition(type, known.DictionaryInterface) || KnownSymbols.IsDefinition(type, known.ReadOnlyDictionaryInterface);
        }

        /// <summary>
        /// Returns whether <paramref name="type"/> cannot be serialized: a pointer, a function pointer, a ref struct, or a native integer.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <returns><see langword="true"/> when XMLESS002 applies.</returns>
        /// <remarks>
        /// <c>nint</c> and <c>nuint</c> are <see cref="System.IntPtr"/> and <see cref="System.UIntPtr"/>, whose
        /// <see cref="ITypeSymbol.SpecialType"/> names them, so their names need no test of their own.
        /// </remarks>
        internal static bool IsUnsupported(ITypeSymbol type)
        {
            return IsUnrepresentable(type)
                || type.SpecialType is SpecialType.System_IntPtr or SpecialType.System_UIntPtr;
        }

        /// <summary>
        /// Returns whether <paramref name="type"/> cannot be a type argument: a pointer, a function pointer, or a ref struct.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <returns><see langword="true"/> when no generated code can name the type in metadata or a type info.</returns>
        internal static bool IsUnrepresentable(ITypeSymbol type)
        {
            return type.TypeKind is TypeKind.Pointer or TypeKind.FunctionPointer || type.IsRefLikeType;
        }

        /// <summary>
        /// Returns the type that keeps <paramref name="type"/> from being serialized: <paramref name="type"/> itself
        /// when <see cref="IsUnsupported"/> refuses it, or what <see cref="FindUnrepresentable"/> finds inside it.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <returns>The type XMLESS002 names, or <see langword="null"/> when nothing is found.</returns>
        internal static ITypeSymbol? FindUnsupported(ITypeSymbol type)
        {
            return IsUnsupported(type) ? type : FindUnrepresentable(type);
        }

        /// <summary>
        /// Returns the type inside <paramref name="type"/> that no generated code can name: <paramref name="type"/>
        /// itself, the element of an array, or a type argument, at any depth.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <returns>
        /// The first pointer, function pointer or ref struct found, such as <c>int*</c> for <c>List&lt;int*[]&gt;</c>;
        /// or <see langword="null"/> when there is none.
        /// </returns>
        /// <remarks>
        /// An array of pointers can be a type argument and a pointer cannot, so a type built from one is named by
        /// no type info either: the generated <c>CreateArrayInfo&lt;int*&gt;</c> does not compile (CS0306), and a
        /// member whose signature holds a pointer needs an unsafe context (CS9363). Such a type is reported once and
        /// left out of everything that is generated.
        /// </remarks>
        internal static ITypeSymbol? FindUnrepresentable(ITypeSymbol type)
        {
            if (IsUnrepresentable(type))
            {
                return type;
            }

            if (type is IArrayTypeSymbol array)
            {
                return FindUnrepresentable(array.ElementType);
            }

            if (type is not INamedTypeSymbol named)
            {
                return null;
            }

            foreach (var argument in named.TypeArguments)
            {
                if (FindUnrepresentable(argument) is { } found)
                {
                    return found;
                }
            }

            // A type nested in a generic type has the type arguments of the type that holds it too.
            return named.ContainingType is { } outer ? FindUnrepresentable(outer) : null;
        }

        /// <summary>
        /// Returns what <paramref name="type"/> is: an object, a scalar, a collection or a dictionary, an enumeration,
        /// or a type the runtime library reads and writes itself.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns>The kind, never <see cref="TypeSpecKind.RuntimeListed"/>.</returns>
        internal static TypeSpecKind KindOf(ITypeSymbol type, KnownSymbols known)
        {
            var root = SymbolHelpers.UnwrapNullable(type);

            // A type with its own converter is the runtime library's whatever else it is, an enumeration included.
            if (IsRuntimeType(root, known))
            {
                return TypeSpecKind.RuntimeOwned;
            }

            if (root.TypeKind is TypeKind.Enum)
            {
                return TypeSpecKind.Enumeration;
            }

            if (SymbolHelpers.IsScalar(root))
            {
                return TypeSpecKind.Scalar;
            }

            if (root is IArrayTypeSymbol || ImplementsEnumerable(root))
            {
                return TypeSpecKind.Collection;
            }

            return TypeSpecKind.Object;
        }

        /// <summary>
        /// Returns whether <paramref name="type"/> implements <see cref="IEnumerable{T}"/>.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <returns><see langword="true"/> when one of the interfaces it implements is <see cref="IEnumerable{T}"/> of any type.</returns>
        internal static bool ImplementsEnumerable(ITypeSymbol type)
        {
            foreach (var implemented in type.AllInterfaces)
            {
                if (implemented.OriginalDefinition.SpecialType is SpecialType.System_Collections_Generic_IEnumerable_T)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The element naming policy, falling back to the property policy.
        /// </summary>
        /// <param name="options">The options.</param>
        /// <returns>The policy.</returns>
        internal static KnownNamingPolicy ElementPolicy(OptionsSpec options)
        {
            return options.ElementNamingPolicy is not KnownNamingPolicy.Unspecified ? options.ElementNamingPolicy : options.PropertyNamingPolicy;
        }

        /// <summary>
        /// The attribute naming policy, falling back to the property policy.
        /// </summary>
        /// <param name="options">The options.</param>
        /// <returns>The policy.</returns>
        internal static KnownNamingPolicy AttributePolicy(OptionsSpec options)
        {
            return options.AttributeNamingPolicy is not KnownNamingPolicy.Unspecified ? options.AttributeNamingPolicy : options.PropertyNamingPolicy;
        }

        /// <summary>
        /// Binds serializable members of <paramref name="type"/>.
        /// </summary>
        /// <param name="type">The CLR type.</param>
        /// <param name="options">The options.</param>
        /// <param name="diagnostics">Diagnostics to report.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <param name="constructor">The constructor the object is created through when it has parameters; otherwise null.</param>
        /// <returns>The members in write order.</returns>
        internal static EquatableArray<MemberSpec> BindMembers(INamedTypeSymbol type, OptionsSpec options, List<Diagnostic> diagnostics, KnownSymbols known, out IMethodSymbol? constructor)
        {
            var members = new List<MemberSpec>();
            var stack = new Stack<INamedTypeSymbol>();
            for (var current = type; current is not null && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
            {
                stack.Push(current);
            }

            // Which of two members with one name is serialized is decided by the runtime library, from the metadata.
            // The write fast path has its members compiled in, so a type with such members goes without one.
            var declared = new HashSet<string>(System.StringComparer.Ordinal);
            var index = 0;
            var reported = diagnostics.Count;
            List<(ISymbol Field, MemberIgnoreCondition Condition)>? neverReadFields = null;
            while (stack.Count > 0)
            {
                // Within a class the properties come before the fields, as the reflection resolver orders them under
                // XmlMemberOrder.PropertiesFirst, the only order the write fast path is used for.
                var current = stack.Pop();
                var declaredMembers = current.GetMembers();
                var inOrder = new List<ISymbol>(declaredMembers.Length);
                inOrder.AddRange(System.Linq.Enumerable.Where(declaredMembers, static member => member is not IFieldSymbol));
                inOrder.AddRange(System.Linq.Enumerable.Where(declaredMembers, static member => member is IFieldSymbol));
                foreach (var member in inOrder)
                {
                    if (member is IPropertySymbol or IFieldSymbol && !member.IsStatic && !member.IsImplicitlyDeclared && !declared.Add(member.Name))
                    {
                        FastPathBlocked = true;
                    }

                    if (member is IFieldSymbol && options.IncludeFields && RequiredMemberAnalyzer.NeverReadCondition(member, known) is { } neverRead)
                    {
                        (neverReadFields ??= []).Add((member, neverRead));
                    }

                    if (TryBindMember(member, options, index, diagnostics, known, out var spec))
                    {
                        members.Add(spec);
                        index++;
                    }
                }
            }

            var textCount = 0;
            foreach (var member in members)
            {
                if (member.IsText || member.IsCData)
                {
                    textCount++;
                }
            }

            if (textCount > 1)
            {
                diagnostics.Add(Diagnostic.Create(XmlDiagnosticDescriptors.MultipleTextMembers, type.Locations[0], type.ToDisplayString()));
            }

            // The sort is stable, so members that tie keep the order they were declared in, as the reflection
            // resolver has it. List<T>.Sort is not stable, and reorders ties once a type has more than a few members.
            var sorted = System.Linq.Enumerable.ToList(
                System.Linq.Enumerable.ThenBy(
                    System.Linq.Enumerable.OrderBy(members, static member => Rank(member)),
                    static member => member.Order ?? 0));
            members.Clear();
            members.AddRange(sorted);

            foreach (var member in members)
            {
                if (!Naming.IsXmlName(member.LocalName) && !member.IsText && !member.IsExtensionData && !member.IsMixed)
                {
                    diagnostics.Add(Diagnostic.Create(XmlDiagnosticDescriptors.InvalidXmlName, type.Locations[0], member.LocalName, type.ToDisplayString() + "." + member.ClrName));
                }
            }

            BindConstructor(type, members, diagnostics, known, out constructor);

            // A field is bound only when the options include fields, which RequiredMemberAnalyzer cannot see, so a
            // required field that is never read is reported here. One that is always ignored is refused before anything
            // else; one that is ignored when reading is refused as it is bound, which it is when nothing else about the
            // type is reported and no constructor parameter fills it.
            var refusedFirst = diagnostics.Count > reported;
            foreach (var (field, condition) in neverReadFields ?? [])
            {
                if (condition is MemberIgnoreCondition.WhenReading
                    && (refusedFirst || !members.Exists(member => member.ClrName == field.Name && member.ConstructorParameter is null)))
                {
                    continue;
                }

                diagnostics.Add(Diagnostic.Create(XmlDiagnosticDescriptors.RequiredMemberNeverRead, type.Locations[0], type.ToDisplayString() + "." + field.Name, condition.ToString()));
            }

            return new EquatableArray<MemberSpec>(members.ToArray());
        }

        /// <summary>
        /// Chooses the constructor the generated metadata calls, by the rules the reflection resolver uses,
        /// and records on each member the parameter it fills.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <param name="members">The members. A member that fills a parameter is replaced by a copy that says so.</param>
        /// <param name="diagnostics">Diagnostics to report.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <param name="chosenConstructor">The constructor the object is created through when it has parameters; otherwise null.</param>
        /// <remarks>
        /// A constructor marked <c>[XmlConstructor]</c> is used. Otherwise the public parameterless constructor
        /// is used, and a value type is created as its default. Otherwise the one public constructor with
        /// parameters is used, as in System.Text.Json and in the reflection resolver. A parameter no
        /// member fills must have a default value. XMLESS005 is reported when the choice is ambiguous, and
        /// XMLESS002 when no constructor can be used. A constructor that is not accessible is called through an accessor.
        /// </remarks>
        internal static void BindConstructor(INamedTypeSymbol type, List<MemberSpec> members, List<Diagnostic> diagnostics, KnownSymbols known, out IMethodSymbol? chosenConstructor)
        {
            chosenConstructor = null;
            // A parameter fills the member with the same C# name or XML name, without regard to case, as the
            // reflection resolver has it: a parameter is conventionally "name" where its property is "Name".
            var names = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            foreach (var member in members)
            {
                names.Add(member.ClrName);
                names.Add(member.LocalName);
            }

            var ignored = IgnoredMembers(type, known);
            var chosen = ChooseConstructor(type, known, out var ambiguous, out var hasParameterless);
            if (ambiguous)
            {
                diagnostics.Add(Diagnostic.Create(XmlDiagnosticDescriptors.AmbiguousConstructors, type.Locations[0], type.ToDisplayString()));
                return;
            }

            if (chosen is null && !hasParameterless && type is { IsAbstract: false, TypeKind: TypeKind.Class })
            {
                // There is no public constructor, and no parameterless one the generated code may call, so there
                // is nothing the metadata can create the object with.
                diagnostics.Add(Diagnostic.Create(XmlDiagnosticDescriptors.UnsupportedType, type.Locations[0], type.ToDisplayString()));
                return;
            }

            chosenConstructor = chosen is { Parameters.Length: > 0 } ? chosen : null;
            if (chosen is null || chosen.Parameters.Length == 0)
            {
                return;
            }

            foreach (var parameter in chosen.Parameters)
            {
                // A member spelled exactly like the parameter is preferred, so two members that differ only by
                // case each take their own parameter.
                var index = members.FindIndex(member => (member.ClrName == parameter.Name || member.LocalName == parameter.Name) && member.ConstructorParameter is null);
                if (index < 0)
                {
                    index = members.FindIndex(member =>
                        (string.Equals(member.ClrName, parameter.Name, System.StringComparison.OrdinalIgnoreCase) || string.Equals(member.LocalName, parameter.Name, System.StringComparison.OrdinalIgnoreCase))
                        && member.ConstructorParameter is null);
                }

                if (index < 0 && ignored.Contains(parameter.Name) && !names.Contains(parameter.Name))
                {
                    // The parameter belongs to a member that is never serialized, so the document cannot
                    // supply it. It takes the default of its type, as the reflection resolver passes it.
                    continue;
                }

                if (index < 0)
                {
                    // No member fills it, or the member already fills an earlier parameter. It is left out
                    // of the call, which only a parameter with a default value allows.
                    if (!parameter.HasExplicitDefaultValue)
                    {
                        diagnostics.Add(Diagnostic.Create(XmlDiagnosticDescriptors.UnsupportedType, type.Locations[0], type.ToDisplayString()));
                        return;
                    }

                    continue;
                }

                members[index] = members[index] with { ConstructorParameter = parameter.Name, ParameterIsRequired = !parameter.HasExplicitDefaultValue };
            }
        }

        /// <summary>
        /// Chooses the constructor an object of <paramref name="type"/> is created through, by the rules the
        /// reflection resolver uses.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <param name="ambiguous">
        /// Set to <see langword="true"/> when more than one constructor is marked <c>[XmlConstructor]</c>, or when
        /// none is marked, there is no public parameterless constructor, and more than one public constructor has
        /// parameters.
        /// </param>
        /// <param name="hasParameterless">Set to <see langword="true"/> when a parameterless constructor generated code may call exists.</param>
        /// <returns>
        /// The constructor marked <c>[XmlConstructor]</c>, or else the one public constructor with parameters when the
        /// object is not created through a parameterless constructor or as the default of a value type; otherwise, and
        /// whenever the choice is ambiguous, <see langword="null"/>.
        /// </returns>
        /// <remarks>
        /// <see cref="BindConstructor"/> binds the members to its parameters, and <see cref="RequiredMemberAnalyzer"/>
        /// asks it which members a constructor fills.
        /// </remarks>
        internal static IMethodSymbol? ChooseConstructor(INamedTypeSymbol type, KnownSymbols known, out bool ambiguous, out bool hasParameterless)
        {
            IMethodSymbol? marked = null;
            var markedCount = 0;
            IMethodSymbol? parameterless = null;
            IMethodSymbol? parameterized = null;
            var parameterizedCount = 0;
            hasParameterless = false;
            foreach (var constructor in type.InstanceConstructors)
            {
                if (SymbolHelpers.GetAttribute(constructor, known.ConstructorAttribute) is not null)
                {
                    marked = constructor;
                    markedCount++;
                }

                if (constructor.Parameters.Length == 0)
                {
                    hasParameterless |= constructor.DeclaredAccessibility is not (Accessibility.Private or Accessibility.Protected or Accessibility.ProtectedAndInternal);
                }

                if (constructor.DeclaredAccessibility is not Accessibility.Public)
                {
                    continue;
                }

                if (constructor.Parameters.Length == 0)
                {
                    parameterless = constructor;
                    continue;
                }

                parameterized = constructor;
                parameterizedCount++;
            }

            // A key and value pair has no setters and no attribute could be put on its constructor, so it is
            // created through the one it has.
            var isPair = KnownSymbols.IsDefinition(type, known.KeyValuePair);
            var usesParameterless = marked is null && !isPair && (parameterless is not null || type.IsValueType);
            ambiguous = markedCount > 1 || (marked is null && !usesParameterless && parameterizedCount > 1);
            return ambiguous ? null : marked ?? (usesParameterless ? null : parameterized);
        }

        /// <summary>
        /// Collects the names of the properties and fields of <paramref name="type"/> and its base types that
        /// are marked <c>[XmlIgnore]</c> with no condition, so they are never serialized.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns>The names, compared without regard to case as constructor parameters are.</returns>
        internal static HashSet<string> IgnoredMembers(INamedTypeSymbol type, KnownSymbols known)
        {
            var ignored = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            for (var current = type; current is not null && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
            {
                foreach (var member in current.GetMembers())
                {
                    if (member is IPropertySymbol or IFieldSymbol
                        && SymbolHelpers.GetAttribute(member, known.IgnoreAttribute) is { } attribute
                        && (MemberIgnoreCondition)SymbolHelpers.GetInt(attribute, AttributeArgumentNames.Condition, (int)MemberIgnoreCondition.Always) is MemberIgnoreCondition.Always)
                    {
                        ignored.Add(member.Name);
                    }
                }
            }

            return ignored;
        }

        /// <summary>
        /// Returns whether <paramref name="symbol"/> carries <c>[XmlDerivedType]</c> in either of its forms, or is
        /// a closed type, whose derived types may be inferred.
        /// </summary>
        /// <param name="symbol">A type or a member.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns><see langword="true"/> when derived types are declared on it, or may be inferred for it.</returns>
        /// <remarks>
        /// Both forms derive from the abstract <c>XmlDerivedTypeAttribute</c>, so one test finds either.
        /// </remarks>
        internal static bool DeclaresDerivedTypes(ISymbol symbol, KnownSymbols known)
        {
            return ClosedDerivedTypes(symbol) is not null || SymbolHelpers.GetAttribute(symbol, known.DerivedTypeAttribute) is not null;
        }

        /// <summary>
        /// Returns whether a member names more than one type with <c>[XmlElement&lt;T&gt;]</c> or with
        /// <c>[XmlArrayItem&lt;T&gt;]</c>, which makes it a choice of elements.
        /// </summary>
        /// <param name="member">The member.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns><see langword="true"/> for a choice.</returns>
        internal static bool HasElementChoice(ISymbol member, KnownSymbols known)
        {
            return SymbolHelpers.GetAttributes(member, known.ElementAttributeOfT).Count > 1
                || SymbolHelpers.GetAttributes(member, known.ArrayItemAttributeOfT).Count > 1;
        }

        /// <summary>
        /// Returns whether a member's element or wrapper is put in no namespace, with an empty string.
        /// </summary>
        /// <param name="member">The member.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns><see langword="true"/> when <c>[XmlElement]</c> or <c>[XmlArray]</c> gives an empty namespace.</returns>
        /// <remarks>
        /// <c>XmlElementAttribute&lt;T&gt;</c> derives from <c>XmlElementAttribute</c>, so it is found too.
        /// </remarks>
        internal static bool HasEmptyNamespace(ISymbol member, KnownSymbols known)
        {
            foreach (var attribute in member.GetAttributes())
            {
                if ((SymbolHelpers.Is(attribute, known.ElementAttribute) || SymbolHelpers.Is(attribute, known.ArrayAttribute))
                    && (SymbolHelpers.GetString(attribute, AttributeArgumentNames.Namespace) ?? SymbolHelpers.GetConstructorString(attribute, 1)) is { Length: 0 })
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Returns whether a member of type <paramref name="type"/> holds values that are written as derived types.
        /// </summary>
        /// <param name="type">The type of a member.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns>
        /// <see langword="true"/> when the type, the type of its items, or a base type of either declares derived
        /// types.
        /// </returns>
        /// <remarks>
        /// The runtime library chooses the derived type for each value. The write fast path writes the declared
        /// type, so a type with such a member goes without one.
        /// </remarks>
        internal static bool HoldsDerivedTypes(ITypeSymbol type, KnownSymbols known)
        {
            type = SymbolHelpers.UnwrapNullable(type);
            if (TryCollectionElement(type, known, out var element))
            {
                type = SymbolHelpers.UnwrapNullable(element);
            }

            for (var current = type; current is not null; current = current.BaseType)
            {
                if (DeclaresDerivedTypes(current, known))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Returns the C# expression for the default value of <paramref name="parameter"/>.
        /// </summary>
        /// <param name="parameter">A parameter with a default value.</param>
        /// <returns>The expression, typed as the parameter.</returns>
        internal static string DefaultExpression(IParameterSymbol parameter)
        {
            var typeName = SymbolHelpers.FullName(parameter.Type);
            return parameter.ExplicitDefaultValue switch
            {
                null => parameter.Type.IsValueType ? "default(" + typeName + ")" : "default(" + typeName + ")!",
                bool flag => flag ? "true" : "false",
                string text => SymbolDisplay.FormatLiteral(text, quote: true),
                char character => SymbolDisplay.FormatLiteral(character, quote: true),
                double.NaN => "double.NaN",
                double.PositiveInfinity => "double.PositiveInfinity",
                double.NegativeInfinity => "double.NegativeInfinity",
                float.NaN => "float.NaN",
                float.PositiveInfinity => "float.PositiveInfinity",
                float.NegativeInfinity => "float.NegativeInfinity",
                var value => "(" + typeName + ")(" + SymbolDisplay.FormatPrimitive(value, quoteStrings: true, useHexadecimalNumbers: false) + ")",
            };
        }

        /// <summary>
        /// Ranks a member for write order: attributes, then text, then elements.
        /// </summary>
        /// <param name="member">The member.</param>
        /// <returns>The rank.</returns>
        internal static int Rank(MemberSpec member)
        {
            if (member.IsAttribute)
            {
                return 0;
            }

            return member.IsText || member.IsCData ? 1 : 2;
        }

        /// <summary>
        /// Tries to bind <paramref name="member"/>.
        /// </summary>
        /// <param name="member">The property or field.</param>
        /// <param name="options">The options.</param>
        /// <param name="index">The discovery index.</param>
        /// <param name="diagnostics">Diagnostics to report.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <param name="spec">The member spec.</param>
        /// <returns><see langword="true"/> when the member is serialized.</returns>
        internal static bool TryBindMember(ISymbol member, OptionsSpec options, int index, List<Diagnostic> diagnostics, KnownSymbols known, out MemberSpec spec)
        {
            spec = default;
            ITypeSymbol memberType;
            bool canSet;
            bool isPublicGet;
            if (member is IPropertySymbol property)
            {
                if (property.IsStatic || property.Parameters.Length > 0 || property.GetMethod is null)
                {
                    return false;
                }

                memberType = property.Type;
                isPublicGet = property.GetMethod.DeclaredAccessibility is Accessibility.Public;
                canSet = property.SetMethod is { DeclaredAccessibility: Accessibility.Public } && !property.SetMethod.IsInitOnly;
            }
            else if (member is IFieldSymbol field && options.IncludeFields)
            {
                if (field.IsStatic || field.IsConst)
                {
                    return false;
                }

                memberType = field.Type;
                isPublicGet = field.DeclaredAccessibility is Accessibility.Public;
                canSet = !field.IsReadOnly;
            }
            else
            {
                return false;
            }

            // A member with derived types, or with a converter of its own, is read and written from the metadata.
            // The write fast path does not write either, so the type goes without one.
            FastPathBlocked |= DeclaresDerivedTypes(member, known) || SymbolHelpers.GetAttribute(member, known.ConverterAttribute) is not null;
            FastPathBlocked |= HoldsDerivedTypes(memberType, known);

            // A choice of elements, and an element put in no namespace, are written from the metadata too.
            FastPathBlocked |= HasElementChoice(member, known) || HasEmptyNamespace(member, known);

            if (SymbolHelpers.GetAttribute(member, known.BclXmlIncludeAttribute) is not null)
            {
                // ContainingType is null only for a symbol that no type contains; a property or field is in one.
                var owner = member.ContainingType!.ToDisplayString();
                diagnostics.Add(Diagnostic.Create(XmlDiagnosticDescriptors.UseXmlDerivedType, SymbolHelpers.LocationOf(member), owner));
            }

            if (IsUnsupported(memberType!))
            {
                diagnostics.Add(Diagnostic.Create(XmlDiagnosticDescriptors.UnsupportedType, SymbolHelpers.LocationOf(member), memberType!.ToDisplayString()));
                return false;
            }

            if (FindUnrepresentable(memberType) is not null)
            {
                // A member of a type built from one no generated code can name, such as int*[], is left out of the
                // write fast path as it is left out of the metadata. Visit reports the type it holds, once.
                return false;
            }

            var include = SymbolHelpers.GetAttribute(member, known.IncludeAttribute) is not null;
            if (!isPublicGet && !include)
            {
                return false;
            }

            // The write fast path reads the member directly, which it cannot do for one that is not accessible from
            // the context. Such a member is read and written through the accessor in the metadata.
            var readable = member is IPropertySymbol { GetMethod: { } getMethod } ? getMethod : member;
            FastPathBlocked |= !(MetadataBuilder.IsAccessible(member, Home!) && MetadataBuilder.IsAccessible(readable, Home!));

            // A member with no attribute follows DefaultIgnoreCondition, which is read from the options when the
            // write fast path runs. That is recorded as MemberIgnoreCondition.FromOptions.
            var ignoreCondition = SymbolHelpers.IgnoreCondition(member, memberType, known);
            var isRequired = SymbolHelpers.GetAttribute(member, known.RequiredAttribute) is not null || member is IPropertySymbol { IsRequired: true } or IFieldSymbol { IsRequired: true };
            if (ignoreCondition is MemberIgnoreCondition.Always)
            {
                return false;
            }

            if (SymbolHelpers.GetAttribute(member, known.ExtensionDataAttribute) is not null)
            {
                // Extension data is kept by the runtime library; the write fast path does not write it.
                FastPathBlocked = true;
                spec = new MemberSpec(member.Name, TypeRef.Of(memberType!), member.Name, "", false, false, false, false, false, "", TypeRef.None, true, false, canSet, MemberIgnoreCondition.Never, null, true, false);
                return true;
            }

            var text = SymbolHelpers.GetAttribute(member, known.TextAttribute);
            var cdata = SymbolHelpers.GetAttribute(member, known.CDataAttribute);
            var element = SymbolHelpers.GetAttribute(member, known.ElementAttribute);
            var attribute = SymbolHelpers.GetAttribute(member, known.AttributeAttribute);
            var mixed = SymbolHelpers.GetAttribute(member, known.MixedAttribute) is not null;
            if (attribute is not null && !SymbolHelpers.IsScalar(memberType!) && SymbolHelpers.GetAttribute(SymbolHelpers.UnwrapNullable(memberType!), known.ConverterAttribute) is null)
            {
                diagnostics.Add(Diagnostic.Create(XmlDiagnosticDescriptors.ComplexTypeAsAttribute, member.Locations[0], member.ContainingType!.ToDisplayString(), member.Name));
                return false;
            }

            if (mixed)
            {
                // Mixed content is read and written from the metadata only.
                FastPathBlocked = true;
                return false;
            }

            if ((text is not null || cdata is not null) && !SymbolHelpers.IsScalar(memberType!) && SymbolHelpers.GetAttribute(SymbolHelpers.UnwrapNullable(memberType!), known.ConverterAttribute) is null)
            {
                diagnostics.Add(Diagnostic.Create(XmlDiagnosticDescriptors.ComplexTypeAsText, member.Locations[0], member.ContainingType!.ToDisplayString(), member.Name));
                return false;
            }

            var propertyName = SymbolHelpers.GetAttribute(member, known.PropertyNameAttribute);
            // XmlPropertyNameAttribute takes its name only through its constructor: its Name property has no setter.
            var xmlName = propertyName is null ? null : SymbolHelpers.GetConstructorString(propertyName, 0);
            var isAttribute = false;
            var isText = false;
            var isCData = false;
            string local;
            var ns = "";
            if (text is not null || cdata is not null)
            {
                isText = true;
                isCData = cdata is not null;
                local = xmlName ?? member.Name;
            }
            else if (attribute is not null)
            {
                isAttribute = true;
                var attributeName = SymbolHelpers.GetString(attribute, AttributeArgumentNames.AttributeName) ?? SymbolHelpers.GetConstructorString(attribute, 0);
                local = xmlName
                    ?? (attributeName is { Length: > 0 }
                        ? attributeName
                        : Naming.Convert(member.Name, AttributePolicy(options)));
                ns = SymbolHelpers.GetString(attribute, AttributeArgumentNames.Namespace) ?? SymbolHelpers.GetConstructorString(attribute, 1) ?? "";
            }
            else if (element is not null)
            {
                var elementName = SymbolHelpers.GetString(element, AttributeArgumentNames.ElementName) ?? SymbolHelpers.GetConstructorString(element, 0);
                local = xmlName
                    ?? (elementName is { Length: > 0 }
                        ? elementName
                        : Naming.Convert(member.Name, ElementPolicy(options)));
                ns = SymbolHelpers.GetString(element, AttributeArgumentNames.Namespace) ?? SymbolHelpers.GetConstructorString(element, 1) ?? "";
            }
            else if (options.DefaultPropertyMapping is PropertyMapping.Attribute && SymbolHelpers.IsScalar(memberType!))
            {
                isAttribute = true;
                local = xmlName ?? Naming.Convert(member.Name, AttributePolicy(options));
            }
            else
            {
                local = xmlName ?? Naming.Convert(member.Name, ElementPolicy(options));
            }

            var orderAttr = SymbolHelpers.GetAttribute(member, known.PropertyOrderAttribute);
            // An order is what the member sets. A member that sets none has no order, which is not the same as zero
            // to a reader of the contract, though it is placed as zero.
            int? order = orderAttr is not null && orderAttr.ConstructorArguments.Length > 0 && orderAttr.ConstructorArguments[0].Value is int o ? o : null;
            if (element is not null && order is null)
            {
                order = SymbolHelpers.GetNullableInt(element, AttributeArgumentNames.Order);
            }

            var isCollection = false;
            var isWrapped = false;
            var itemLocal = "";
            var itemType = TypeRef.None;
            if (!isAttribute && !isText && TryCollectionElement(memberType!, known, out var elementType))
            {
                isCollection = true;
                var array = SymbolHelpers.GetAttribute(member, known.ArrayAttribute);
                var arrayItem = SymbolHelpers.GetAttribute(member, known.ArrayItemAttribute);
                // [XmlArray] wraps a collection, and so does the default of the options unless [XmlElement] says
                // the items are the member's own elements.
                isWrapped = array is not null || (options.DefaultCollectionMapping is CollectionMapping.Wrapped && element is null);
                if (array is not null)
                {
                    var arrayName = SymbolHelpers.GetString(array, AttributeArgumentNames.ElementName) ?? SymbolHelpers.GetConstructorString(array, 0);
                    local = xmlName
                        ?? (arrayName is { Length: > 0 }
                            ? arrayName
                            : Naming.Convert(member.Name, ElementPolicy(options)));
                    ns = SymbolHelpers.GetString(array, AttributeArgumentNames.Namespace) ?? "";
                    order ??= SymbolHelpers.GetNullableInt(array, AttributeArgumentNames.Order);
                }

                itemType = TypeRef.Of(elementType);
                itemLocal = arrayItem is not null && (SymbolHelpers.GetString(arrayItem, AttributeArgumentNames.ElementName) ?? SymbolHelpers.GetConstructorString(arrayItem, 0)) is { Length: > 0 } itemName
                    ? itemName
                    : isWrapped
                        ? XmlTypeNameSymbols.ElementName(elementType, ElementPolicy(options), known)
                        : local;

                // An item with a namespace of its own is written by the engine, which declares the namespace.
                FastPathBlocked |= isWrapped && arrayItem is not null && SymbolHelpers.GetString(arrayItem, AttributeArgumentNames.Namespace) is not null;
            }

            var isNillable = !memberType!.IsValueType || memberType.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T || isCollection;
            // What the annotation says is recorded whatever the options are: the write fast path reads
            // RespectNullableAnnotations when it runs.
            var originalType = member.OriginalDefinition is IPropertySymbol originalProperty ? originalProperty.Type : ((IFieldSymbol)member.OriginalDefinition).Type;
            // IsNullable = false says something only of a member that can hold null.
            var neverNil = isNillable && SymbolHelpers.NillableIfSet(member, known, out _) is false;
            spec = new MemberSpec(
                member.Name,
                TypeRef.Of(memberType),
                local,
                ns,
                isAttribute,
                isText,
                isCData,
                isCollection,
                isWrapped,
                itemLocal,
                itemType,
                isNillable,
                isRequired,
                canSet,
                ignoreCondition,
                order,
                false,
                mixed)
            {
                NeverNil = neverNil,
                NullGetOwner = SymbolHelpers.RefusesNull(member, memberType, originalType, forRead: true, known) ? SymbolHelpers.FullName(member.ContainingType!) : null,
                NeverNilOwner = neverNil && !(isCollection && !isWrapped) ? SymbolHelpers.FullName(member.ContainingType!) : null,
            };
            return true;
        }

        /// <summary>
        /// Returns whether <paramref name="type"/> is a collection and its element type.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <param name="elementType">The element type.</param>
        /// <returns><see langword="true"/> for arrays and <c>IEnumerable&lt;T&gt;</c>.</returns>
        internal static bool TryCollectionElement(ITypeSymbol type, KnownSymbols known, out ITypeSymbol elementType)
        {
            elementType = type;
            if (type.SpecialType is SpecialType.System_String || SymbolHelpers.IsScalar(type))
            {
                return false;
            }

            // A dictionary enumerates pairs and an element node enumerates its children. Neither is written
            // as a list of them: the runtime library writes each as what it is.
            if (TryDictionaryTypes(type, known, out _, out _) || IsRuntimeType(SymbolHelpers.UnwrapNullable(type), known))
            {
                return false;
            }

            if (type is IArrayTypeSymbol array)
            {
                elementType = array.ElementType;
                return true;
            }

            // IEnumerable<T> has one type argument, so the definition says all there is to test.
            foreach (var implemented in type.AllInterfaces)
            {
                if (implemented.OriginalDefinition.SpecialType is SpecialType.System_Collections_Generic_IEnumerable_T)
                {
                    elementType = implemented.TypeArguments[0];
                    return true;
                }
            }

            if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IEnumerable_T } named)
            {
                elementType = named.TypeArguments[0];
                return true;
            }

            return false;
        }

        #endregion

    }

}
