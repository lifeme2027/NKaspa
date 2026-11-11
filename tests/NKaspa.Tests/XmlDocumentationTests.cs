using System.Xml.Linq;
using Xunit;

namespace NKaspa.Tests
{
    /// <summary>
    /// Checks that generated <c>NKaspa.xml</c> is well-formed and that
    /// <see cref="TransactionBuilder.Verify(Transaction)"/> no longer ships unrelated exception text.
    /// </summary>
    public class XmlDocumentationTests
    {
        [Fact]
        public void Package_xml_is_well_formed()
        {
            var xml = LoadLibraryXml();
            Assert.NotNull(xml.Root);
            Assert.True(xml.Descendants("member").Any());
        }

        [Fact]
        public void Verify_exception_docs_do_not_contain_unrelated_rpc_or_hash_text()
        {
            var xml = LoadLibraryXml();
            var verify = xml.Descendants("member")
                .Single(m => (string?)m.Attribute("name") == "M:NKaspa.TransactionBuilder.Verify(NKaspa.Transaction)");
            var text = verify.ToString(SaveOptions.DisableFormatting);

            Assert.DoesNotContain("wRPC request is missing a numeric id", text, StringComparison.Ordinal);
            Assert.DoesNotContain("BLAKE2b digest size must be from 1 to 64 bytes", text, StringComparison.Ordinal);
            Assert.DoesNotContain("{i.ToString()}", text, StringComparison.Ordinal);
            Assert.DoesNotContain("Set PointOfView or ChainBlock", text, StringComparison.Ordinal);
            Assert.DoesNotContain("ConsensusSeqCommitException", text, StringComparison.Ordinal);
            Assert.Contains("A null transaction", text, StringComparison.Ordinal);
            Assert.Contains("OverflowException", text, StringComparison.Ordinal);
            Assert.Contains("NotSupportedException", text, StringComparison.Ordinal);
        }

        [Fact]
        public void Verify_returns_false_for_a_null_transaction_and_does_not_throw()
        {
            var builder = new TransactionBuilder(Network.Testnet);
            Assert.False(builder.Verify(null!));
        }

        private static XDocument LoadLibraryXml()
        {
            var assemblyPath = typeof(TransactionBuilder).Assembly.Location;
            var xmlPath = Path.Combine(Path.GetDirectoryName(assemblyPath)!, "NKaspa.xml");
            Assert.True(File.Exists(xmlPath), "NKaspa.xml was not copied next to the library assembly.");
            return XDocument.Load(xmlPath);
        }
    }
}
