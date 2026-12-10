using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// Finds the derived types of a closed type, and gives a generic one the type arguments it passes to a closed
    /// type that has its own, as the runtime library does when it reflects.
    /// </summary>
    /// <remarks>
    /// The runtime library reads the derived types from <c>IsClosedTypeAttribute.DerivedTypes</c> and builds the
    /// bindings itself, in that order, in a generated context as under reflection. What the generator must give
    /// it is each constructed generic derived type, which it cannot construct under Native AOT, and the type info
    /// of every derived type. Both follow the rule <c>XmlObjectBinder.SolveClosedDerivedArguments</c> follows.
    /// </remarks>
    internal static class ClosedTypeHierarchy
    {

        #region Public Methods

        /// <summary>
        /// Adds the generic derived types of a closed type, each with the closed type it derives from.
        /// </summary>
        /// <param name="closedType">A type that may be closed.</param>
        /// <param name="pairs">The list the pairs are added to: the closed type and the derived type, both with their type arguments.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <remarks>
        /// The runtime library cannot give a generic type its arguments under Native AOT, so the generated
        /// metadata names each constructed type. A derived type that is closed itself is followed, as
        /// <see cref="AddClosedDerivedTypes"/> follows it.
        /// </remarks>
        internal static void AddClosedDerivedPairs(INamedTypeSymbol closedType, List<(string Closed, string Derived)> pairs, KnownSymbols known)
        {
            if (DerivedTypes(closedType) is not { } listedTypes)
            {
                return;
            }

            foreach (var listed in listedTypes)
            {
                if (ConstructClosedDerived(closedType, listed, known, out var isGeneric) is not { } derived)
                {
                    continue;
                }

                if (isGeneric)
                {
                    pairs.Add((SymbolHelpers.FullName(closedType), SymbolHelpers.FullName(derived)));
                }

                AddClosedDerivedPairs(derived, pairs, known);
            }
        }

        /// <summary>
        /// Adds the derived types of a closed type that an instance can have.
        /// </summary>
        /// <param name="closedType">A type that may be closed.</param>
        /// <param name="found">The list the types are added to.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <remarks>
        /// A derived type that is closed itself cannot be created, so its own derived types are added in its
        /// place. A generic derived type is given the type arguments it passes to <paramref name="closedType"/>.
        /// </remarks>
        internal static void AddClosedDerivedTypes(INamedTypeSymbol closedType, List<ITypeSymbol> found, KnownSymbols known)
        {
            if (DerivedTypes(closedType) is not { } listedTypes)
            {
                return;
            }

            foreach (var listed in listedTypes)
            {
                if (ConstructClosedDerived(closedType, listed, known, out _) is not { } derived)
                {
                    continue;
                }

                if (IsClosedType(derived))
                {
                    AddClosedDerivedTypes(derived, found, known);
                }
                else
                {
                    found.Add(derived);
                }
            }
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
        /// Returns a derived type of a closed type with the type arguments it passes to that closed type.
        /// </summary>
        /// <param name="closedType">The closed type, with its type arguments.</param>
        /// <param name="listed">A derived type as <see cref="DerivedTypes"/> lists it: as it is declared.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <param name="isGeneric">When this method returns, whether the derived type, or a type that holds it, has type parameters.</param>
        /// <returns>
        /// The derived type, or null when no type arguments make it derive from <paramref name="closedType"/>, or
        /// the ones that do break one of its constraints.
        /// </returns>
        /// <remarks>
        /// A constructed type whose arguments break a constraint is an error in C#, so the context cannot name it,
        /// and the runtime library does not construct it when it reflects.
        /// </remarks>
        internal static INamedTypeSymbol? ConstructClosedDerived(INamedTypeSymbol closedType, INamedTypeSymbol listed, KnownSymbols known, out bool isGeneric)
        {
            var parameters = AllTypeParameters(listed);
            isGeneric = parameters.Count > 0;
            if (SolveClosedDerivedArguments(closedType, listed, known.Compilation) is not { } arguments
                || !SatisfiesConstraints(parameters, arguments, known.Compilation))
            {
                return null;
            }

            return Construct(listed, arguments, arguments.Length);
        }

        /// <summary>
        /// Returns the types declared to derive from a closed type, or null when <paramref name="symbol"/> is not a closed type.
        /// </summary>
        /// <param name="symbol">A type or a member.</param>
        /// <returns>
        /// The derived types as they are declared: a generic one as its definition. The list is empty for a closed
        /// type nothing derives from.
        /// </returns>
        /// <remarks>
        /// <para>
        /// These are the types <c>IsClosedTypeAttribute.DerivedTypes</c> lists at run time, which is what the
        /// reflection resolver reads: every type of the assembly of the closed type whose base type is a
        /// construction of it, nested ones included. A type in another assembly cannot derive from a closed type,
        /// and a type that derives from one through another type is listed for that type. The compiler does not
        /// return the attribute from <see cref="ISymbol.GetAttributes"/>, and
        /// <see cref="ITypeSymbol.GetClosedDerivedTypeInfo"/> leaves out a generic derived type whose type
        /// parameter it passes only inside another type, as <c>Nest&lt;T&gt; : Duo&lt;List&lt;T&gt;, int&gt;</c>
        /// does, so the assembly is searched.
        /// </para>
        /// <para>
        /// Before .NET 11 the base library has no <c>IsClosedTypeAttribute</c>. A program may declare one so that
        /// the compiler accepts <see langword="closed"/>, but the runtime library built for that .NET infers no
        /// derived types, so the type is not treated as closed here either, and the generated context does what
        /// the reflection resolver does.
        /// </para>
        /// </remarks>
        internal static List<INamedTypeSymbol>? DerivedTypes(ISymbol symbol)
        {
            if (!IsClosedType(symbol))
            {
                return null;
            }

            var definition = ((INamedTypeSymbol)symbol).OriginalDefinition;
            var listed = new List<INamedTypeSymbol>();
            AddDirectlyDerivedTypes(definition.ContainingAssembly.GlobalNamespace, definition, listed);
            return listed;
        }

        /// <summary>
        /// Returns whether <paramref name="symbol"/> is a closed type whose derived types the runtime library can infer.
        /// </summary>
        /// <param name="symbol">A type or a member.</param>
        /// <returns><see langword="true"/> for a closed type of a program built against .NET 11 or later.</returns>
        internal static bool IsClosedType(ISymbol symbol)
        {
            return symbol is INamedTypeSymbol { IsClosed: true } type && BaseLibraryHasClosedTypes(type);
        }

        /// <summary>
        /// Returns the type arguments a derived type passes to a closed type.
        /// </summary>
        /// <param name="closedType">The closed type, with its type arguments.</param>
        /// <param name="definition">The definition of a type that derives from the definition of <paramref name="closedType"/>.</param>
        /// <param name="compilation">The compilation, which says when two types are the same type.</param>
        /// <returns>
        /// The type arguments of <paramref name="definition"/>, those of the types that hold it first, as the
        /// runtime orders them; or null when none make it derive from <paramref name="closedType"/>.
        /// </returns>
        /// <remarks>
        /// The base type of <paramref name="definition"/> that is a construction of the definition of
        /// <paramref name="closedType"/> names it with type arguments built from the type parameters of
        /// <paramref name="definition"/>. Each is matched with the type argument of <paramref name="closedType"/>
        /// in its place: a type parameter takes that argument; an array, or a constructed generic type, must be
        /// one of the same kind whose element type or type arguments match in turn; and any other type must be the
        /// same type, as the runtime sees it: tuple element names, <see langword="dynamic"/> and
        /// <see langword="object"/> are not told apart. A type parameter used twice must take the same argument
        /// both times. A definition that leaves a type parameter unmatched, which C# does not allow for a derived
        /// type of a closed type, or does not derive from the definition of <paramref name="closedType"/>, gives null.
        /// </remarks>
        internal static ITypeSymbol[]? SolveClosedDerivedArguments(INamedTypeSymbol closedType, INamedTypeSymbol definition, Compilation compilation)
        {
            var parameters = AllTypeParameters(definition);
            for (var current = definition.BaseType; current is not null; current = current.BaseType)
            {
                if (!SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, closedType.OriginalDefinition))
                {
                    continue;
                }

                var solved = new ITypeSymbol?[parameters.Count];
                if (!UnifyNamed(current, closedType, parameters, solved, compilation))
                {
                    return null;
                }

                var arguments = new ITypeSymbol[solved.Length];
                for (var i = 0; i < solved.Length; i++)
                {
                    if (solved[i] is not { } argument)
                    {
                        return null;
                    }

                    arguments[i] = argument;
                }

                return arguments;
            }

            return null;
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Adds the types of a namespace, at any depth, whose base type is a construction of <paramref name="definition"/>.
        /// </summary>
        /// <param name="container">The namespace.</param>
        /// <param name="definition">The definition of a closed type.</param>
        /// <param name="listed">The list the types are added to.</param>
        private static void AddDirectlyDerivedTypes(INamespaceSymbol container, INamedTypeSymbol definition, List<INamedTypeSymbol> listed)
        {
            foreach (var inner in container.GetNamespaceMembers())
            {
                AddDirectlyDerivedTypes(inner, definition, listed);
            }

            foreach (var type in container.GetTypeMembers())
            {
                AddDirectlyDerivedTypes(type, definition, listed);
            }
        }

        /// <summary>
        /// Adds a type, and the types nested in it at any depth, whose base type is a construction of <paramref name="definition"/>.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <param name="definition">The definition of a closed type.</param>
        /// <param name="listed">The list the types are added to.</param>
        private static void AddDirectlyDerivedTypes(INamedTypeSymbol type, INamedTypeSymbol definition, List<INamedTypeSymbol> listed)
        {
            // An interface has no base type.
            if (type.BaseType is { } baseType && SymbolEqualityComparer.Default.Equals(baseType.OriginalDefinition, definition))
            {
                listed.Add(type);
            }

            foreach (var nested in type.GetTypeMembers())
            {
                AddDirectlyDerivedTypes(nested, definition, listed);
            }
        }

        /// <summary>
        /// Returns the type arguments of a type, those of the types that hold it first.
        /// </summary>
        /// <param name="type">A named type.</param>
        /// <returns>The type arguments, in the order the runtime gives them.</returns>
        private static List<ITypeSymbol> AllTypeArguments(INamedTypeSymbol type)
        {
            var arguments = type.ContainingType is { } container ? AllTypeArguments(container) : [];
            arguments.AddRange(type.TypeArguments);
            return arguments;
        }

        /// <summary>
        /// Returns the type parameters of a type, those of the types that hold it first.
        /// </summary>
        /// <param name="type">A named type.</param>
        /// <returns>The type parameters, in the order the runtime gives them.</returns>
        private static List<ITypeParameterSymbol> AllTypeParameters(INamedTypeSymbol type)
        {
            var parameters = type.ContainingType is { } container ? AllTypeParameters(container) : [];
            parameters.AddRange(type.TypeParameters);
            return parameters;
        }

        /// <summary>
        /// Constructs a definition, and the types that hold it, from type arguments in the order the runtime gives them.
        /// </summary>
        /// <param name="definition">A type definition.</param>
        /// <param name="arguments">The type arguments of <paramref name="definition"/> and of the types that hold it, outermost first.</param>
        /// <param name="count">How many of <paramref name="arguments"/> belong to <paramref name="definition"/> and the types that hold it.</param>
        /// <returns>The constructed type.</returns>
        private static INamedTypeSymbol Construct(INamedTypeSymbol definition, IReadOnlyList<ITypeSymbol> arguments, int count)
        {
            var start = count - definition.Arity;
            var type = definition;

            // Arguments before this type's own belong to the types that hold it, which are constructed first.
            if (start > 0)
            {
                var container = Construct(definition.ContainingType!, arguments, start);
                type = container.GetTypeMembers(definition.Name, definition.Arity)[0];
            }

            if (definition.Arity == 0)
            {
                return type;
            }

            var own = new ITypeSymbol[definition.Arity];
            for (var i = 0; i < own.Length; i++)
            {
                own[i] = arguments[start + i];
            }

            return type.Construct(own);
        }

        /// <summary>
        /// Returns whether a type argument meets a <see langword="new()"/> constraint.
        /// </summary>
        /// <param name="argument">The type argument.</param>
        /// <returns><see langword="true"/> for a value type, and for a class that is not abstract and has a public constructor without parameters.</returns>
        private static bool HasPublicParameterlessConstructor(ITypeSymbol argument)
        {
            if (argument.IsValueType)
            {
                return true;
            }

            if (argument is not INamedTypeSymbol { IsAbstract: false } named)
            {
                return false;
            }

            foreach (var constructor in named.InstanceConstructors)
            {
                if (constructor.Parameters.IsEmpty && constructor.DeclaredAccessibility is Accessibility.Public)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Returns the position of a type parameter among the type parameters of a type and the types that hold it.
        /// </summary>
        /// <param name="parameters">The type parameters, as <see cref="AllTypeParameters"/> gives them.</param>
        /// <param name="parameter">One of them.</param>
        /// <returns>Its position.</returns>
        /// <remarks>
        /// A type can name in its base type, and in its constraints, only its own type parameters and those of the
        /// types that hold it, so <paramref name="parameter"/> is one of <paramref name="parameters"/>.
        /// </remarks>
        private static int IndexOf(List<ITypeParameterSymbol> parameters, ITypeParameterSymbol parameter)
        {
            return parameters.FindIndex(candidate => SymbolEqualityComparer.Default.Equals(candidate, parameter));
        }

        /// <summary>
        /// Returns whether two types are the same type at run time.
        /// </summary>
        /// <param name="first">A type.</param>
        /// <param name="second">Another type.</param>
        /// <param name="compilation">The compilation.</param>
        /// <returns><see langword="true"/> when there is an identity conversion between them.</returns>
        /// <remarks>
        /// C# has an identity conversion between types that differ only in tuple element names, in
        /// <see langword="dynamic"/> for <see langword="object"/>, or in nullable annotations, which are all one
        /// type at run time.
        /// </remarks>
        private static bool IsIdentity(ITypeSymbol first, ITypeSymbol second, Compilation compilation)
        {
            return compilation.ClassifyConversion(first, second).IsIdentity;
        }

        /// <summary>
        /// Returns whether type arguments meet the constraints of the type parameters they are given for.
        /// </summary>
        /// <param name="parameters">The type parameters of a type and of the types that hold it.</param>
        /// <param name="arguments">A type argument for each.</param>
        /// <param name="compilation">The compilation, which classifies a conversion to a constraint type.</param>
        /// <returns><see langword="true"/> when C# accepts the constructed type, which is when the runtime constructs it.</returns>
        /// <remarks>
        /// A type argument meets a constraint type when it converts to it, with the other type arguments in place
        /// of their type parameters, by an identity, an implicit reference, or a boxing conversion; a nullable value
        /// type meets none by boxing, because the runtime boxes its value and not the nullable type.
        /// </remarks>
        private static bool SatisfiesConstraints(List<ITypeParameterSymbol> parameters, ITypeSymbol[] arguments, Compilation compilation)
        {
            for (var i = 0; i < parameters.Count; i++)
            {
                var parameter = parameters[i];
                var argument = arguments[i];
                var isNullable = argument.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T;
                if ((parameter.HasReferenceTypeConstraint && !argument.IsReferenceType)
                    || (parameter.HasValueTypeConstraint && (!argument.IsValueType || isNullable))
                    || (parameter.HasUnmanagedTypeConstraint && !argument.IsUnmanagedType)
                    || (parameter.HasConstructorConstraint && !HasPublicParameterlessConstructor(argument)))
                {
                    return false;
                }

                foreach (var constraintType in parameter.ConstraintTypes)
                {
                    var conversion = compilation.ClassifyConversion(argument, Substitute(constraintType, parameters, arguments, compilation));
                    if (!conversion.IsIdentity && !(conversion.IsImplicit && (conversion.IsReference || (conversion.IsBoxing && !isNullable))))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Puts type arguments in place of the type parameters a type is built from.
        /// </summary>
        /// <param name="type">A constraint type, built from <paramref name="parameters"/>.</param>
        /// <param name="parameters">The type parameters of a type and of the types that hold it.</param>
        /// <param name="arguments">A type argument for each.</param>
        /// <param name="compilation">The compilation, which makes array types.</param>
        /// <returns>The type with the arguments in place.</returns>
        private static ITypeSymbol Substitute(ITypeSymbol type, List<ITypeParameterSymbol> parameters, ITypeSymbol[] arguments, Compilation compilation)
        {
            switch (type)
            {
                case ITypeParameterSymbol parameter:
                    return arguments[IndexOf(parameters, parameter)];

                case IArrayTypeSymbol array:
                    return compilation.CreateArrayTypeSymbol(Substitute(array.ElementType, parameters, arguments, compilation), array.Rank);

                case INamedTypeSymbol { IsGenericType: true } named:
                    var substituted = new List<ITypeSymbol>();
                    foreach (var argument in AllTypeArguments(named))
                    {
                        substituted.Add(Substitute(argument, parameters, arguments, compilation));
                    }

                    return Construct(named.OriginalDefinition, substituted, substituted.Count);

                default:
                    return type;
            }
        }

        /// <summary>
        /// Matches a type built from type parameters with the type it stands for, and records what each type parameter takes.
        /// </summary>
        /// <param name="pattern">A type argument a derived type passes to its base type, built from its type parameters.</param>
        /// <param name="actual">The type argument of the closed type in its place.</param>
        /// <param name="parameters">The type parameters of the derived type and of the types that hold it.</param>
        /// <param name="solved">The type argument each of <paramref name="parameters"/> has taken so far.</param>
        /// <param name="compilation">The compilation.</param>
        /// <returns><see langword="true"/> when <paramref name="pattern"/> can stand for <paramref name="actual"/>.</returns>
        private static bool Unify(ITypeSymbol pattern, ITypeSymbol actual, List<ITypeParameterSymbol> parameters, ITypeSymbol?[] solved, Compilation compilation)
        {
            switch (pattern)
            {
                case ITypeParameterSymbol parameter:
                    var index = IndexOf(parameters, parameter);
                    var taken = solved[index] ??= actual;
                    return IsIdentity(taken, actual, compilation);

                case IArrayTypeSymbol array:
                    return actual is IArrayTypeSymbol other && other.Rank == array.Rank && Unify(array.ElementType, other.ElementType, parameters, solved, compilation);

                case INamedTypeSymbol { IsGenericType: true } named:
                    return actual is INamedTypeSymbol actualNamed && UnifyNamed(named, actualNamed, parameters, solved, compilation);

                default:
                    return IsIdentity(pattern, actual, compilation);
            }
        }

        /// <summary>
        /// Matches a named type built from type parameters with a construction of the same definition, type
        /// argument by type argument, those of the types that hold it first.
        /// </summary>
        /// <param name="pattern">The named type built from type parameters.</param>
        /// <param name="actual">The type it stands for.</param>
        /// <param name="parameters">The type parameters of the derived type and of the types that hold it.</param>
        /// <param name="solved">The type argument each of <paramref name="parameters"/> has taken so far.</param>
        /// <param name="compilation">The compilation.</param>
        /// <returns><see langword="true"/> when both are constructions of one definition whose type arguments match.</returns>
        private static bool UnifyNamed(INamedTypeSymbol pattern, INamedTypeSymbol actual, List<ITypeParameterSymbol> parameters, ITypeSymbol?[] solved, Compilation compilation)
        {
            if (!SymbolEqualityComparer.Default.Equals(pattern.OriginalDefinition, actual.OriginalDefinition))
            {
                return false;
            }

            var patterns = AllTypeArguments(pattern);
            var actuals = AllTypeArguments(actual);
            for (var i = 0; i < patterns.Count; i++)
            {
                if (!Unify(patterns[i], actuals[i], parameters, solved, compilation))
                {
                    return false;
                }
            }

            return true;
        }

        #endregion

    }

}
