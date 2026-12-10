using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// A scalar member marked <c>[XmlCData]</c> is written by the write fast path as the reflection resolver writes it,
    /// whatever the culture of the thread. Each test compiles a program with the generator and runs it.
    /// </summary>
    /// <remarks>
    /// The section holds the text the member's converter writes, as it would without <c>[XmlCData]</c>. Text made by
    /// <c>ToString()</c> would follow the culture of the thread, and is not the schema form of a <see cref="bool"/>, a
    /// <see cref="System.DateTime"/> or a <c>byte[]</c> in any culture, so it would not read back.
    /// </remarks>
    [TestClass]
    public class XmlSerializerGeneratedCDataTests
    {

        #region Public Methods

        [TestMethod]
        public void CDataOfAScalar_IsWrittenInItsSchemaForm_WhateverTheCulture()
        {
            XmlSerializerGeneratorTests.RunGenerated(GeneratedProgram.Usings + """
                public sealed class Reading
                {
                    [XmlAttribute]
                    public string? Unit { get; set; }

                    [XmlCData]
                    public double Value { get; set; }
                }

                public sealed class Stamp
                {
                    [XmlCData]
                    public DateTime At { get; set; }
                }

                public sealed class Flag
                {
                    [XmlCData]
                    public bool On { get; set; }
                }

                public sealed class Amount
                {
                    [XmlCData]
                    public decimal? Value { get; set; }
                }

                public sealed class Blob
                {
                    [XmlCData]
                    public byte[]? Data { get; set; }
                }

                public enum Tone { Low, High }

                public sealed class Pitch
                {
                    [XmlCData]
                    public Tone Tone { get; set; }
                }

                [XmlSerializable<Reading>]
                [XmlSerializable<Stamp>]
                [XmlSerializable<Flag>]
                [XmlSerializable<Amount>]
                [XmlSerializable<Blob>]
                [XmlSerializable<Pitch>]
                internal partial class AppXmlContext : XmlSerializerContext
                {
                }

                [XmlSourceGenerationOptions(GenerationMode = XmlSourceGenerationMode.Serialization)]
                [XmlSerializable<Reading>]
                [XmlSerializable<Stamp>]
                [XmlSerializable<Flag>]
                [XmlSerializable<Amount>]
                [XmlSerializable<Blob>]
                [XmlSerializable<Pitch>]
                internal partial class FastXmlContext : XmlSerializerContext
                {
                }

                public static class Use
                {
                    private static XmlSerializerOptions Plain() => new() { OmitXmlDeclaration = true };

                    private static XmlSerializerOptions Xml11() => new() { XmlVersion = XmlVersion.Version11 };

                    public static string Run()
                    {
                        // A culture that writes 1,5 and 14.03.2026 09:30:00, made from the invariant culture so the
                        // program does not depend on the culture data of the machine.
                        var comma = (CultureInfo)CultureInfo.InvariantCulture.Clone();
                        comma.NumberFormat.NumberDecimalSeparator = ",";
                        comma.DateTimeFormat.ShortDatePattern = "dd.MM.yyyy";
                        var culture = CultureInfo.CurrentCulture;
                        CultureInfo.CurrentCulture = comma;
                        try
                        {
                            return string.Join("\n",
                                Both.Write(new Reading { Unit = "m", Value = 1.5 }, new AppXmlContext(Plain()).Reading, new FastXmlContext(Plain()).Reading, Plain(),
                                    r => r.Unit + " " + r.Value.ToString(CultureInfo.InvariantCulture)),
                                Both.Write(new Stamp { At = new DateTime(2026, 3, 14, 9, 30, 0, DateTimeKind.Utc) }, new AppXmlContext(Plain()).Stamp, new FastXmlContext(Plain()).Stamp, Plain(),
                                    s => s.At.ToString("O", CultureInfo.InvariantCulture)),
                                Both.Write(new Flag { On = true }, new AppXmlContext(Plain()).Flag, new FastXmlContext(Plain()).Flag, Plain(), f => f.On ? "on" : "off"),
                                Both.Write(new Amount { Value = 1234.5m }, new AppXmlContext(Plain()).Amount, new FastXmlContext(Plain()).Amount, Plain(),
                                    a => a.Value!.Value.ToString(CultureInfo.InvariantCulture)),
                                Both.Write(new Blob { Data = [1, 2, 3] }, new AppXmlContext(Plain()).Blob, new FastXmlContext(Plain()).Blob, Plain(), b => string.Join(" ", b.Data!)),
                                Both.Write(new Pitch { Tone = Tone.High }, new AppXmlContext(Plain()).Pitch, new FastXmlContext(Plain()).Pitch, Plain(), p => p.Tone.ToString()),
                                Both.Write(new Reading { Value = 2.5 }, new AppXmlContext(Xml11()).Reading, new FastXmlContext(Xml11()).Reading, Xml11(),
                                    r => r.Value.ToString(CultureInfo.InvariantCulture)));
                        }
                        finally
                        {
                            CultureInfo.CurrentCulture = culture;
                        }
                    }
                }
                """ + GeneratedProgram.Harness).Should().Be(string.Join("\n",
                // A value in a CDATA section is the same text it is in an element: the schema form, which reads back.
                "<Reading Unit=\"m\"><![CDATA[1.5]]></Reading>", "fast path: same", "reflection: same", "m 1.5", "m 1.5",
                "<Stamp><![CDATA[2026-03-14T09:30:00Z]]></Stamp>", "fast path: same", "reflection: same", "2026-03-14T09:30:00.0000000Z", "2026-03-14T09:30:00.0000000Z",
                "<Flag><![CDATA[true]]></Flag>", "fast path: same", "reflection: same", "on", "on",
                "<Amount><![CDATA[1234.5]]></Amount>", "fast path: same", "reflection: same", "1234.5", "1234.5",
                "<Blob><![CDATA[AQID]]></Blob>", "fast path: same", "reflection: same", "1 2 3", "1 2 3",
                "<Pitch><![CDATA[High]]></Pitch>", "fast path: same", "reflection: same", "High", "High",
                "<?xml version=\"1.1\" encoding=\"utf-8\"?><Reading><![CDATA[2.5]]></Reading>", "fast path: same", "reflection: same", "2.5", "2.5"));
        }

        #endregion

    }

}
