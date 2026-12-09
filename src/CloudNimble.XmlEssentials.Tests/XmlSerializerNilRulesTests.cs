using System;
using System.Text;
using System.Threading.Tasks;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Tests.POCOs;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// What an explicitly written <see cref="XmlElementAttribute.IsNullable"/> does: <see langword="true"/> states the
    /// default, so a required member marked nillable accepts <c>xsi:nil</c> and is written as nil as one that says nothing
    /// is, and a member marked not nillable refuses <c>xsi:nil</c> and leaves a null out. These are the rows of an element
    /// declaration in XML Schema Part 1: <c>nillable</c> decides whether <c>xsi:nil</c> is valid, and <c>minOccurs</c>
    /// whether the element may be absent.
    /// </summary>
    [TestClass]
    public class XmlSerializerNilRulesTests
    {

        #region Fields

        private const string NilShipment = "<NillableRequiredShipment xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><Count xsi:nil=\"true\"/><Shipped xsi:nil=\"true\"/></NillableRequiredShipment>";

        private const string NilDiscount = "<NonNillableOptionalOrder xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><Discount xsi:nil=\"true\"/></NonNillableOptionalOrder>";

        private const string NilDiscountMessage = "The member 'Discount' cannot be nil. Path: /NonNillableOptionalOrder/Discount | LineNumber: 1 | BytePositionInLine: 107.";

        private static readonly XmlSerializerOptions Bare = new() { TypeInfoResolver = DefaultXmlTypeInfoResolver.Instance, OmitXmlDeclaration = true };

        #endregion

        #region Public Methods

        [TestMethod]
        public void ConflictingChoice_IsRefused()
        {
            FluentActions.Invoking(() => XmlSerializer.Serialize(new ConflictingNillableChoice(), Bare))
                .Should().ThrowExactly<InvalidOperationException>().Which.Message.Should().Be(
                    "The member 'Value' on type 'CloudNimble.XmlEssentials.Tests.POCOs.ConflictingNillableChoice' sets XmlElementAttribute.IsNullable to both true and false. Set the same value on each.");
        }

        [TestMethod]
        public void IsNullable_IsFalseUntilSet()
        {
            (new XmlElementAttribute().IsNullable + "," + new XmlElementAttribute { IsNullable = true }.IsNullable + "," + new XmlElementAttribute<int> { IsNullable = false }.IsNullable)
                .Should().Be("False,True,False");
            (new XmlArrayAttribute().IsNullable + "," + new XmlArrayAttribute { IsNullable = true }.IsNullable + "," + new XmlArrayAttribute("Items") { IsNullable = false }.IsNullable)
                .Should().Be("False,True,False");
        }

        [TestMethod]
        public void NillableRequired_Absent_IsMissing()
        {
            FluentActions.Invoking(() => XmlSerializer.Deserialize<NillableRequiredShipment>("<NillableRequiredShipment><Count>3</Count></NillableRequiredShipment>", Bare))
                .Should().ThrowExactly<XmlException>().Which.Message.Should().Be("The required member 'Shipped' is missing. Path: /NillableRequiredShipment | LineNumber: 1 | BytePositionInLine: 70.");
        }

        [TestMethod]
        public void NillableRequired_Nil_IsReadAsNull()
        {
            var shipment = XmlSerializer.Deserialize<NillableRequiredShipment>(NilShipment, Bare)!;
            ((shipment.Count?.ToString() ?? "null") + "," + (shipment.Shipped ?? "null")).Should().Be("null,null");
        }

        [TestMethod]
        public async Task NillableRequired_Nil_IsReadAsNull_FromAStream()
        {
            var shipment = (await XmlSerializer.DeserializeAsync<NillableRequiredShipment>(new TrickleStream(Encoding.UTF8.GetBytes(NilShipment), 7), Bare))!;
            ((shipment.Count?.ToString() ?? "null") + "," + (shipment.Shipped ?? "null")).Should().Be("null,null");
        }

        [TestMethod]
        public void NillableRequired_Null_IsWrittenAsNil()
        {
            XmlSerializer.Serialize(new NillableRequiredShipment { Count = null, Shipped = null }, Bare).Should().Be(
                "<NillableRequiredShipment><Count xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/><Shipped xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/></NillableRequiredShipment>");
        }

        [TestMethod]
        public void NillableValueType_IsRefused()
        {
            FluentActions.Invoking(() => XmlSerializer.Serialize(new NillableValueTypeElement(), Bare))
                .Should().ThrowExactly<InvalidOperationException>().Which.Message.Should().Be(
                    "The member 'Count' on type 'CloudNimble.XmlEssentials.Tests.POCOs.NillableValueTypeElement' sets XmlElementAttribute.IsNullable to true, and its type 'System.Int32' cannot be null. Declare it as Nullable<System.Int32>.");
        }

        [TestMethod]
        public void NonNillableOptional_Absent_IsNull()
        {
            var order = XmlSerializer.Deserialize<NonNillableOptionalOrder>("<NonNillableOptionalOrder/>", Bare)!;
            ((order.Discount ?? "null") + "," + (order.Quantity?.ToString() ?? "null")).Should().Be("null,null");
        }

        [TestMethod]
        public void NonNillableOptional_Nil_IsRefused()
        {
            FluentActions.Invoking(() => XmlSerializer.Deserialize<NonNillableOptionalOrder>(NilDiscount, Bare))
                .Should().ThrowExactly<XmlException>().Which.Message.Should().Be(NilDiscountMessage);
            FluentActions.Invoking(() => XmlSerializer.Deserialize<NonNillableOptionalOrder>(
                    "<NonNillableOptionalOrder xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><Quantity xsi:nil=\"true\"/></NonNillableOptionalOrder>", Bare))
                .Should().ThrowExactly<XmlException>().Which.Message.Should().Be("The member 'Quantity' cannot be nil. Path: /NonNillableOptionalOrder/Quantity | LineNumber: 1 | BytePositionInLine: 107.");
        }

        [TestMethod]
        public async Task NonNillableOptional_Nil_IsRefused_FromAStream()
        {
            (await FluentActions.Awaiting(() => XmlSerializer.DeserializeAsync<NonNillableOptionalOrder>(new TrickleStream(Encoding.UTF8.GetBytes(NilDiscount), 7), Bare).AsTask())
                .Should().ThrowExactlyAsync<XmlException>()).Which.Message.Should().Be(NilDiscountMessage);
        }

        [TestMethod]
        public void NonNillableOptional_Null_IsLeftOut()
        {
            XmlSerializer.Serialize(new NonNillableOptionalOrder(), Bare).Should().Be("<NonNillableOptionalOrder/>");
            XmlSerializer.Serialize(new NonNillableOptionalOrder(), new XmlSerializerOptions(Bare) { DefaultIgnoreCondition = XmlIgnoreCondition.Never }).Should().Be("<NonNillableOptionalOrder/>");
            XmlSerializer.Serialize(new NonNillableOptionalOrder { Discount = "5%", Quantity = 2 }, Bare).Should().Be(
                "<NonNillableOptionalOrder><Discount>5%</Discount><Quantity>2</Quantity></NonNillableOptionalOrder>");
        }

        [TestMethod]
        public void PropertyInfo_ReportsTheExplicitValue()
        {
            var properties = Bare.GetTypeInfo<NonNillableOptionalOrder>().Properties;
            (properties[0].IsNillable + "," + properties[1].IsNillable).Should().Be("False,False");
            var required = Bare.GetTypeInfo<NillableRequiredShipment>().Properties;
            (required[0].IsNillable + "," + required[0].IsRequired + "," + required[1].IsNillable + "," + required[1].IsRequired).Should().Be("True,True,True,True");
            var wrappers = Bare.GetTypeInfo<WrappedNilCaseRequired>().Properties[0].IsNillable + "," + Bare.GetTypeInfo<WrappedNilCaseRequiredNeverNil>().Properties[0].IsNillable;
            wrappers.Should().Be("True,False");
        }

        [TestMethod]
        public void WrapperAttribute_OnAMemberThatIsNotACollection_SaysNothingAboutNil()
        {
            // XmlArray names the element of a collection only; on any other member it is passed over, IsNullable with it.
            const string NilValue = "<WrapperOnAScalar><Value xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/></WrapperOnAScalar>";
            var read = XmlSerializer.Deserialize<WrapperOnAScalar>(NilValue, Bare)!;
            ((read.Value ?? "null") + "," + Bare.GetTypeInfo<WrapperOnAScalar>().Properties[0].IsNillable + "\n" + XmlSerializer.Serialize(new WrapperOnAScalar(), Bare))
                .Should().Be("null,True\n<WrapperOnAScalar><Value xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"/></WrapperOnAScalar>");
        }

        #endregion

    }

}
