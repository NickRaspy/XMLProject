using System.IO;
using System.Xml;
using System.Xml.Xsl;

namespace XMLProject.Services
{
    public interface IXsltTransformer
    {
        void Transform(string inputXmlPath, string xsltPath, string outputXmlPath);
    }

    public class XsltTransformer : IXsltTransformer
    {
        public void Transform(string inputXmlPath, string xsltPath, string outputXmlPath)
        {
            var transform = new XslCompiledTransform();
            using var xsltReader = XmlReader.Create(xsltPath, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
            transform.Load(xsltReader);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputXmlPath)) ?? ".");
            using var inputReader = XmlReader.Create(inputXmlPath, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
            using var writer = XmlWriter.Create(outputXmlPath, new XmlWriterSettings { Indent = true, Encoding = System.Text.Encoding.UTF8 });
            transform.Transform(inputReader, writer);
        }
    }
}
