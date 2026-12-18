using System.IO;
using System.Security.Cryptography.X509Certificates;
using CertTool.Services;


namespace CertTool.Models.Jwk
{
    public class PubKeyHandler
    {
        public string GetPublicKey(string filename)
        {
            var pubKey = File.ReadAllText(filename);
            return pubKey;
        }

        public string? GetPublicKeyFromSertificate(string kid)
        {
            // Prefer a portable certificate file when supplied; otherwise use the OS store.
            var certificatePath = Environment.GetEnvironmentVariable("CERTTOOL_CERTIFICATE_FILE");
            if (!string.IsNullOrWhiteSpace(certificatePath) && File.Exists(certificatePath))
            {
                using var imported = X509CertificateLoader.LoadCertificateFromFile(certificatePath);
                if (!string.Equals(imported.Thumbprint, kid, StringComparison.OrdinalIgnoreCase)) return null;
                using var rsa = imported.GetRSAPublicKey();
                return rsa?.ExportRSAPublicKeyPem();
            }
            var cert = CertificateStoreLookup.FindByThumbprint(kid);
            if (cert is null) return null;
                       

            try
            {
                var rsaPublicKey = cert.PublicKey.GetRSAPublicKey();

                if (rsaPublicKey == null) return null;

                var rsaPublicKeyPem = rsaPublicKey.ExportRSAPublicKeyPem();

                if (!string.IsNullOrEmpty(rsaPublicKeyPem))
                {
                    return rsaPublicKeyPem;
                }
                return "";
            }
            catch (Exception) 
            {
                return null;
            }                                     
        }      
    }
}   

