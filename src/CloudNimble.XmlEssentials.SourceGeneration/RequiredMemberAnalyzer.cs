using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// Reports a required property whose ignore condition means the document is never read into it, which the runtime
    /// library refuses when the type is first used.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A member is required when it has <c>[XmlRequired]</c> or the C# <see langword="required"/> modifier. The runtime
    /// library refuses a required member that is ignored <c>Always</c> before it binds any member of the type, unless a
    /// member of a derived type that is not ignored has its name and takes its place: such a member is never read, and a
    /// constructor parameter of its name is given the default of its type. It refuses one that is ignored
    /// <c>WhenReading</c> as it binds the member, last, unless a parameter of the constructor the object is created
    /// through fills it.
    /// </para>
    /// <para>
    /// It looks at every type the binder binds as an object with members, whether or not a generated context lists it,
    /// so a type that is only serialized through reflection is checked as well: a class or struct that is not a
    /// collection, a dictionary, a single value or a type with a converter of its own, and an abstract class or an
    /// interface only when it declares derived types. As when a type is bound, the members of its base types count, an
    /// ignored override stands for the property it overrides, a property of a derived type with the same C# name and
    /// XML name replaces one of a base type, and the diagnostic is on the type and names the member through it. Only a
    /// property the binder takes is looked at: an instance property with a getter and no parameters, public or marked
    /// <c>[XmlInclude]</c>. A field is bound only when the options include fields, which they do not by default, so a
    /// field is left to <see cref="SerializerGenerator"/>, which knows the options of a context.
    /// </para>
    /// <para>
    /// A member ignored <c>WhenReading</c> is reported only when the binder would reach it. It is not reported when it
    /// is extension data, which is always read, or of a type that cannot be serialized; when the binder refuses the type
    /// first, for a property's own attributes, for more than one member of extension data, or for content it cannot
    /// read (two text members, two of mixed content, mixed content or text beside elements); or when the constructor is
    /// refused first, because the choice is ambiguous or a parameter without a default matches no member. Each
    /// parameter fills one member, by the rule of the binder: the first, in the order members are written, whose C# name
    /// or XML name is the parameter's name, and else the first whose name is the parameter's without regard to case. A
    /// parameter that matches no member could match one under a naming policy, so a member whose XML name a naming
    /// policy makes is not reported when there is one. Other refusals of a type, such as two members of one XML name,
    /// are not looked at.
    /// </para>
    /// </remarks>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class RequiredMemberAnalyzer : DiagnosticAnalyzer
    {

        #region Public Properties

        /// <inheritdoc />
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(XmlDiagnosticDescriptors.RequiredMemberNeverRead);

        #endregion

        #region Public Methods

        /// <inheritdoc />
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSymbolAction(AnalyzeType, SymbolKind.NamedType);
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Reports each required member of one type that is never read.
        /// </summary>
        /// <param name="context">The symbol to look at.</param>
        internal static void AnalyzeType(SymbolAnalysisContext context)
        {
            foreach (var diagnostic in Check((INamedTypeSymbol)context.Symbol, KnownSymbols.Get(context.Compilation)))
            {
                context.ReportDiagnostic(diagnostic);
            }
        }

        /// <summary>
        /// Takes the properties of a type as the binder takes them, from the most derived type down.
        /// </summary>
        /// <param name="properties">The properties of the type and its base types, base types first.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <param name="models">Receives the properties the binder maps, base types first, each of which it reads the attributes of.</param>
        /// <param name="bound">Receives the properties of <paramref name="models"/> that are bound: those that no property of a derived type with the same C# name and the same XML name replaces.</param>
        /// <returns>The required properties that are always ignored, which the binder refuses before it binds anything.</returns>
        /// <remarks>
        /// An ignored override stands for the property it overrides, so that one is not taken at all. A required
        /// property that is always ignored is refused unless a property of a derived type that is not ignored has its
        /// name and takes its place.
        /// </remarks>
        internal static HashSet<ISymbol> BindMembers(List<ISymbol> properties, KnownSymbols known, out List<ISymbol> models, out HashSet<ISymbol> bound)
        {
            var neverRead = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            var ignored = new Dictionary<string, IPropertySymbol>(StringComparer.Ordinal);
            var taken = new HashSet<string>(StringComparer.Ordinal);
            models = [];
            for (var index = properties.Count - 1; index >= 0; index--)
            {
                var property = (IPropertySymbol)properties[index];
                if (ignored.TryGetValue(property.Name, out var hidden) && IsVirtual(hidden) && IsVirtual(property) && SymbolEqualityComparer.Default.Equals(hidden.Type, property.Type))
                {
                    continue;
                }

                if (SymbolHelpers.CandidateMemberType(property, known) is { } memberType && SymbolHelpers.IgnoreCondition(property, memberType, known) is MemberIgnoreCondition.Always)
                {
                    if (IsRequired(property, known) && !taken.Contains(property.Name))
                    {
                        neverRead.Add(property);
                    }

                    if (!ignored.ContainsKey(property.Name))
                    {
                        ignored.Add(property.Name, property);
                    }

                    continue;
                }

                taken.Add(property.Name);
                if (SymbolHelpers.IsMapped(property, known))
                {
                    models.Insert(0, property);
                }
            }

            bound = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            var names = new HashSet<string>(StringComparer.Ordinal);
            for (var index = models.Count - 1; index >= 0; index--)
            {
                if (names.Add(models[index].Name + " " + Rank(models[index], known) + " " + LocalName(models[index], known)))
                {
                    bound.Add(models[index]);
                }
            }

            return neverRead;
        }

        /// <summary>
        /// Returns a diagnostic for each required property of a type, declared or inherited, that the runtime library
        /// refuses because it is never read.
        /// </summary>
        /// <param name="type">A named type.</param>
        /// <param name="known">The known types of the compilation the type is in.</param>
        /// <returns>
        /// The diagnostics, the members of the furthest base type first; empty when every required member is read, or
        /// when the type is not bound as an object with members.
        /// </returns>
        internal static List<Diagnostic> Check(INamedTypeSymbol type, KnownSymbols known)
        {
            var diagnostics = new List<Diagnostic>();
            if (!IsBoundAsObject(type, known))
            {
                return diagnostics;
            }

            // The properties, base types first, in the order the binder finds them.
            var hierarchy = new Stack<INamedTypeSymbol>();
            for (var current = type; current is not null && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
            {
                hierarchy.Push(current);
            }

            var properties = new List<ISymbol>();
            while (hierarchy.Count > 0)
            {
                foreach (var member in hierarchy.Pop().GetMembers())
                {
                    if (member is IPropertySymbol)
                    {
                        properties.Add(member);
                    }
                }
            }

            var neverRead = BindMembers(properties, known, out var models, out var bound);
            HashSet<ISymbol>? filled = null;
            var readRefused = false;
            var unmatched = false;
            foreach (var property in properties)
            {
                MemberIgnoreCondition condition;
                if (neverRead.Contains(property))
                {
                    condition = MemberIgnoreCondition.Always;
                }
                else if (bound.Contains(property) && NeverReadCondition(property, known) is MemberIgnoreCondition.WhenReading)
                {
                    filled ??= FilledMembers(type, models, bound, known, out readRefused, out unmatched);
                    if (readRefused || filled.Contains(property) || (unmatched && IsNamedByPolicy(property, known)))
                    {
                        continue;
                    }

                    condition = MemberIgnoreCondition.WhenReading;
                }
                else
                {
                    continue;
                }

                diagnostics.Add(Diagnostic.Create(XmlDiagnosticDescriptors.RequiredMemberNeverRead, type.Locations[0], type.ToDisplayString() + "." + property.Name, condition.ToString()));
            }

            return diagnostics;
        }

        /// <summary>
        /// Returns the XML name the attributes of a member give it, as the binder chooses among them.
        /// </summary>
        /// <param name="member">A property or field.</param>
        /// <param name="memberType">The type of the member.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns>
        /// The name from <c>[XmlPropertyName]</c>, or else the name <c>[XmlAttribute]</c>, an <c>[XmlElement]</c> that
        /// is not one of a choice of elements or, on a collection, <c>[XmlArray]</c> gives; <see langword="null"/> when
        /// none gives one.
        /// </returns>
        internal static string? ExplicitName(ISymbol member, ITypeSymbol memberType, KnownSymbols known)
        {
            if (SymbolHelpers.GetAttribute(member, known.PropertyNameAttribute) is { } propertyName)
            {
                // XmlPropertyNameAttribute takes its name only through its constructor.
                return SymbolHelpers.GetConstructorString(propertyName, 0);
            }

            // More than one [XmlElement<T>] is a choice of elements, which is written under the member's own name.
            var element = SymbolHelpers.GetAttributes(member, known.ElementAttributeOfT).Count > 1 ? null : SymbolHelpers.GetAttribute(member, known.ElementAttribute);
            var named = SymbolHelpers.GetAttribute(member, known.AttributeAttribute) is { } attribute
                ? SymbolHelpers.GetString(attribute, AttributeArgumentNames.AttributeName) ?? SymbolHelpers.GetConstructorString(attribute, 0)
                : element is not null
                    ? SymbolHelpers.GetString(element, AttributeArgumentNames.ElementName) ?? SymbolHelpers.GetConstructorString(element, 0)
                    : SymbolHelpers.GetAttribute(member, known.ArrayAttribute) is { } array && TypeGraphWalker.TryCollectionElement(memberType, known, out _)
                        ? SymbolHelpers.GetString(array, AttributeArgumentNames.ElementName) ?? SymbolHelpers.GetConstructorString(array, 0)
                        : null;
            return named is { Length: > 0 } ? named : null;
        }

        /// <summary>
        /// Returns the properties the parameters of the constructor an object is created through fill, as the binder
        /// matches them.
        /// </summary>
        /// <param name="type">The type that is bound.</param>
        /// <param name="models">The properties the binder maps, base types first.</param>
        /// <param name="bound">The properties of <paramref name="models"/> that are bound.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <param name="refused">
        /// Set to <see langword="true"/> when the binder refuses the type before it reads a member: a property is
        /// refused for its own attributes, there is more than one member of extension data, the bound properties are
        /// content the binder refuses, the choice of constructor is ambiguous, or a parameter without a default matches
        /// no member.
        /// </param>
        /// <param name="unmatched">Set to <see langword="true"/> when a parameter matches no member, which a naming policy could change.</param>
        /// <returns>The properties a parameter fills; empty when the object is not created through a constructor with parameters.</returns>
        internal static HashSet<ISymbol> FilledMembers(INamedTypeSymbol type, List<ISymbol> models, HashSet<ISymbol> bound, KnownSymbols known, out bool refused, out bool unmatched)
        {
            var filled = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            refused = false;
            unmatched = false;
            var members = new List<ISymbol>();
            var extensionData = 0;
            foreach (var property in models)
            {
                refused |= IsRefusedFirst(property, known);
                if (!bound.Contains(property))
                {
                    continue;
                }

                if (SymbolHelpers.GetAttribute(property, known.ExtensionDataAttribute) is not null)
                {
                    extensionData++;
                    continue;
                }

                members.Add(property);
            }

            // The binder refuses more than one member of extension data, and content it cannot read, before it binds a
            // member. An abstract class or an interface is never created, so nothing fills its members.
            refused |= extensionData > 1 || IsContentRefused(members, known);
            if (refused || type.IsAbstract)
            {
                return filled;
            }

            var constructor = TypeGraphWalker.ChooseConstructor(type, known, out var ambiguous, out _);
            refused = ambiguous;
            if (constructor is null)
            {
                return filled;
            }

            // The binder matches the parameters with the members in the order they are written. The sort is stable.
            var ordered = System.Linq.Enumerable.ToList(
                System.Linq.Enumerable.ThenBy(
                    System.Linq.Enumerable.OrderBy(members, member => Rank(member, known)),
                    member => Order(member, known)));
            var ignored = TypeGraphWalker.IgnoredMembers(type, known);
            foreach (var parameter in constructor.Parameters)
            {
                var index = FindMember(ordered, parameter.Name, known);
                if (index >= 0)
                {
                    filled.Add(ordered[index]);
                    continue;
                }

                // A parameter of a member that is always ignored is given the default of its type, as one with a
                // default is. Any other is not a serialized member, and the type is refused.
                refused |= !parameter.HasExplicitDefaultValue && !ignored.Contains(parameter.Name);
                unmatched = true;
            }

            return filled;
        }

        /// <summary>
        /// Returns the member a constructor parameter fills, as the binder finds it.
        /// </summary>
        /// <param name="members">The members the binder maps, in the order they are written.</param>
        /// <param name="parameterName">The name of the parameter.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns>
        /// The index of the first member whose C# name or XML name is the parameter's name, or else of the first whose
        /// name is the parameter's without regard to case; -1 when there is none.
        /// </returns>
        internal static int FindMember(List<ISymbol> members, string parameterName, KnownSymbols known)
        {
            foreach (var comparison in new[] { StringComparison.Ordinal, StringComparison.OrdinalIgnoreCase })
            {
                for (var index = 0; index < members.Count; index++)
                {
                    var member = members[index];
                    if (string.Equals(member.Name, parameterName, comparison) || string.Equals(LocalName(member, known), parameterName, comparison))
                    {
                        return index;
                    }
                }
            }

            return -1;
        }

        /// <summary>
        /// Returns whether the binder binds a type as an object with members.
        /// </summary>
        /// <param name="type">A named type.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns>
        /// <see langword="true"/> for a class, struct or interface that is not a single value, a collection, a
        /// dictionary, a type the runtime library reads and writes as XML, or a type with a converter of its own; an
        /// abstract class or an interface only when it, or for a class a base class, declares derived types with
        /// <c>[XmlDerivedType]</c>, or <c>[XmlPolymorphic]</c> on it asks for its derived types to be inferred.
        /// </returns>
        /// <remarks>
        /// These are the rules of <c>XmlObjectBinder.IsObjectType</c> under the default options, and of the choice of
        /// converter before it.
        /// </remarks>
        internal static bool IsBoundAsObject(INamedTypeSymbol type, KnownSymbols known)
        {
            if (type.TypeKind is not (TypeKind.Class or TypeKind.Struct or TypeKind.Interface)
                || SymbolHelpers.IsScalar(type)
                || TypeGraphWalker.IsRuntimeType(type, known)
                || TypeGraphWalker.TryCollectionElement(type, known, out _)
                || TypeGraphWalker.TryDictionaryTypes(type, known, out _, out _)
                || SymbolHelpers.GetAttribute(type, known.ConverterAttribute) is not null)
            {
                return false;
            }

            if (!type.IsAbstract)
            {
                return true;
            }

            if (SymbolHelpers.GetAttribute(type, known.PolymorphicAttribute) is { } polymorphic && SymbolHelpers.GetBool(polymorphic, AttributeArgumentNames.InferClosedTypePolymorphism))
            {
                return true;
            }

            for (var current = type; current is not null; current = current.BaseType)
            {
                if (SymbolHelpers.GetAttribute(current, known.DerivedTypeAttribute) is not null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Returns whether the binder refuses the content of a type: what its bound members say its element holds.
        /// </summary>
        /// <param name="members">The bound members, extension data left out.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns>
        /// <see langword="true"/> for more than one text member, more than one member of mixed content, mixed content
        /// beside text or elements, and text beside elements, as <c>XmlObjectBinder.ValidateSimpleContent</c> refuses them.
        /// </returns>
        internal static bool IsContentRefused(List<ISymbol> members, KnownSymbols known)
        {
            var text = 0;
            var mixed = 0;
            var elements = 0;
            foreach (var member in members)
            {
                // An attribute is neither: it is beside the content.
                switch (Rank(member, known))
                {
                    case 1:
                        text++;
                        break;
                    case 2 when SymbolHelpers.GetAttribute(member, known.MixedAttribute) is not null:
                        mixed++;
                        break;
                    case 2:
                        elements++;
                        break;
                }
            }

            return text > 1 || mixed > 1 || (mixed > 0 && text + elements > 0) || (text > 0 && elements > 0);
        }

        /// <summary>
        /// Returns whether the XML name of a member is one a naming policy makes.
        /// </summary>
        /// <param name="member">A property.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns>
        /// <see langword="true"/> when no attribute names it and it is not the text of its element, whose name is its C#
        /// name whatever the options are.
        /// </returns>
        internal static bool IsNamedByPolicy(ISymbol member, KnownSymbols known)
        {
            return ExplicitName(member, ((IPropertySymbol)member).Type, known) is null
                && SymbolHelpers.GetAttribute(member, known.TextAttribute) is null
                && SymbolHelpers.GetAttribute(member, known.CDataAttribute) is null;
        }

        /// <summary>
        /// Returns whether the binder refuses a member it maps for the member's own attributes, before it reads any member
        /// of the type.
        /// </summary>
        /// <param name="member">A property the binder maps.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns>
        /// <see langword="true"/> when its attributes put it in two places, it is an attribute or text and its type is
        /// not a single value, it is mixed content and not a collection of <c>XmlMixedContentItem</c>, or its
        /// <c>IsNullable</c> is set to both values or to <see langword="true"/> on a type that cannot be null.
        /// </returns>
        /// <remarks>
        /// A type has a converter of its own through <c>[XmlConverter]</c> on the member or on the type. One the
        /// options give is not known here, so a type is a single value only when it is a scalar or has the attribute.
        /// </remarks>
        internal static bool IsRefusedFirst(ISymbol member, KnownSymbols known)
        {
            if (MemberPlacementAnalyzer.IsRefused(member, known))
            {
                return true;
            }

            var type = ((IPropertySymbol)member).Type;
            var isSingleValue = SymbolHelpers.IsScalar(type)
                || SymbolHelpers.GetAttribute(member, known.ConverterAttribute) is not null
                || SymbolHelpers.GetAttribute(SymbolHelpers.UnwrapNullable(type), known.ConverterAttribute) is not null;
            if (Rank(member, known) is not 2 && !isSingleValue)
            {
                return true;
            }

            var isCollection = TypeGraphWalker.TryCollectionElement(type, known, out var itemType);
            if (SymbolHelpers.GetAttribute(member, known.MixedAttribute) is not null && !(isCollection && KnownSymbols.IsDefinition(itemType, known.MixedContentItem)))
            {
                return true;
            }

            var canHoldNull = !type.IsValueType || type.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T || isCollection;
            var nillable = SymbolHelpers.NillableIfSet(member, known, out var conflict);
            return conflict || (nillable is true && !canHoldNull);
        }

        /// <summary>
        /// Returns whether a member is required when an object is read.
        /// </summary>
        /// <param name="member">A property or field.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns><see langword="true"/> for a member with the C# <see langword="required"/> modifier or <c>[XmlRequired]</c>.</returns>
        internal static bool IsRequired(ISymbol member, KnownSymbols known)
        {
            return member is IPropertySymbol { IsRequired: true } or IFieldSymbol { IsRequired: true }
                || SymbolHelpers.GetAttribute(member, known.RequiredAttribute) is not null;
        }

        /// <summary>
        /// Returns whether a property is virtual as reflection says it: declared <see langword="virtual"/>,
        /// <see langword="abstract"/> or <see langword="override"/>.
        /// </summary>
        /// <param name="property">A property.</param>
        /// <returns><see langword="true"/> when its accessors are virtual methods.</returns>
        internal static bool IsVirtual(IPropertySymbol property)
        {
            return property.IsVirtual || property.IsOverride || property.IsAbstract;
        }

        /// <summary>
        /// Returns the XML name of a member under the default options, which have no naming policy.
        /// </summary>
        /// <param name="member">A property.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns>The name its attributes give it, or else its C# name.</returns>
        internal static string LocalName(ISymbol member, KnownSymbols known)
        {
            return ExplicitName(member, ((IPropertySymbol)member).Type, known) ?? member.Name;
        }

        /// <summary>
        /// Returns the ignore condition that keeps a required member from being read, when the binder refuses the
        /// member for it.
        /// </summary>
        /// <param name="member">A member of a type.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns>
        /// <see cref="MemberIgnoreCondition.Always"/> for a required property or field the binder takes that is always
        /// ignored, whatever else is true of it; <see cref="MemberIgnoreCondition.WhenReading"/> for one that is ignored
        /// when reading, is not extension data and is of a type that can be serialized; otherwise <see langword="null"/>.
        /// </returns>
        internal static MemberIgnoreCondition? NeverReadCondition(ISymbol member, KnownSymbols known)
        {
            // The member must be one the binder takes, whatever its ignore condition: that condition is the point.
            if (SymbolHelpers.CandidateMemberType(member, known) is not { } memberType || !IsRequired(member, known))
            {
                return null;
            }

            return SymbolHelpers.IgnoreCondition(member, memberType, known) switch
            {
                // Refused before the binder binds any member.
                MemberIgnoreCondition.Always => MemberIgnoreCondition.Always,

                // Refused as the member is bound, which a type that cannot be serialized never is, and extension data
                // is always read.
                MemberIgnoreCondition.WhenReading when !TypeGraphWalker.IsUnsupported(memberType)
                    && SymbolHelpers.GetAttribute(member, known.ExtensionDataAttribute) is null => MemberIgnoreCondition.WhenReading,
                _ => null,
            };
        }

        /// <summary>
        /// Returns the place a member sets for itself in the order members are written.
        /// </summary>
        /// <param name="member">A property.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns>
        /// The order <c>[XmlPropertyOrder]</c> gives, or else the <c>Order</c> of its element attribute or, on a
        /// collection, of <c>[XmlArray]</c>; zero when it sets none, as the binder places it.
        /// </returns>
        internal static int Order(ISymbol member, KnownSymbols known)
        {
            if (SymbolHelpers.GetAttribute(member, known.PropertyOrderAttribute) is { } orderAttribute
                && System.Linq.ImmutableArrayExtensions.FirstOrDefault(orderAttribute.ConstructorArguments).Value is int order)
            {
                return order;
            }

            return (SymbolHelpers.GetAttribute(member, known.ElementAttribute) is { } element ? SymbolHelpers.GetNullableInt(element, AttributeArgumentNames.Order) : null)
                ?? (SymbolHelpers.GetAttribute(member, known.ArrayAttribute) is { } array && TypeGraphWalker.TryCollectionElement(((IPropertySymbol)member).Type, known, out _)
                    ? SymbolHelpers.GetNullableInt(array, AttributeArgumentNames.Order)
                    : null)
                ?? 0;
        }

        /// <summary>
        /// Returns the rank of a member in the order members are written: attributes, then text, then elements.
        /// </summary>
        /// <param name="member">A property.</param>
        /// <param name="known">The known types of the compilation.</param>
        /// <returns>0 for an attribute, 1 for text, and 2 for an element.</returns>
        internal static int Rank(ISymbol member, KnownSymbols known)
        {
            return SymbolHelpers.GetAttribute(member, known.AttributeAttribute) is not null ? 0
                : SymbolHelpers.GetAttribute(member, known.TextAttribute) is not null || SymbolHelpers.GetAttribute(member, known.CDataAttribute) is not null ? 1
                : 2;
        }

        #endregion

    }

}
