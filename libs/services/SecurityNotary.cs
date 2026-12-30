using System.Numerics;
using System.Security.Cryptography;
using System.Text;

using Aisaka.Dto.Users;
using Aisaka.Models.Sessions;
using Aisaka.Models.Users;
using FFMpegCore;
using static Aisaka.Services.GameInstancesService;

namespace Aisaka.Services
{
    public class SecurityNotary
    {
        // we now need to do our own sha 1 signing since rhel deprecated sha 1, amazing
        private static readonly byte[] Sha1DigestInfoPrefix =
        {
            0x30, 0x21, 0x30, 0x09, 0x06, 0x05, 0x2b, 0x0e,
            0x03, 0x02, 0x1a, 0x05, 0x00, 0x04, 0x14
        };

        public string CreateSignature(string script)
        {
            using RSA rsa = RSA.Create();
            rsa.ImportFromPem(File.ReadAllText("PrivateKey.pem"));
            RSAParameters keyParams = rsa.ExportParameters(true);

            byte[] data = Encoding.UTF8.GetBytes(script);
            byte[] signature = SignPkcs1Sha1Raw(data, keyParams);

            return Convert.ToBase64String(signature);
        }

        private static byte[] SignPkcs1Sha1Raw(byte[] data, RSAParameters keyParams)
        {
            byte[] hash = SHA1.HashData(data);
            byte[] digestInfo = new byte[Sha1DigestInfoPrefix.Length + hash.Length];
            Sha1DigestInfoPrefix.CopyTo(digestInfo, 0);
            hash.CopyTo(digestInfo, Sha1DigestInfoPrefix.Length);

            int keySizeBytes = keyParams.Modulus!.Length;
            int paddingLength = keySizeBytes - digestInfo.Length - 3;
            if (paddingLength < 8)
            {
                throw new InvalidOperationException("RSA key too small for SHA-1 PKCS#1 v1.5 padding.");
            }

            byte[] em = new byte[keySizeBytes];
            em[0] = 0x00;
            em[1] = 0x01;
            for (int i = 0; i < paddingLength; i++)
            {
                em[2 + i] = 0xFF;
            }
            em[2 + paddingLength] = 0x00;
            digestInfo.CopyTo(em, 3 + paddingLength);

            var m = new BigInteger(em, isUnsigned: true, isBigEndian: true);
            var d = new BigInteger(keyParams.D!, isUnsigned: true, isBigEndian: true);
            var n = new BigInteger(keyParams.Modulus!, isUnsigned: true, isBigEndian: true);

            BigInteger s = BigInteger.ModPow(m, d, n);

            byte[] signature = s.ToByteArray(isUnsigned: true, isBigEndian: true);
            if (signature.Length == keySizeBytes)
            {
                return signature;
            }

            byte[] padded = new byte[keySizeBytes];
            Array.Copy(signature, 0, padded, keySizeBytes - signature.Length, signature.Length);
            return padded;
        }

        public string SignScript(string script)
        {
            script = "\r\n" + script;
            string signature = CreateSignature(script);
            return $"--rbxsig4%{signature}%{script}";
        }

        [Obsolete("Use GenerateClientVerificationTicket")]
        public string GenerateClientTicketV4(long userId, string username, string jobId, string dateTime, long accountAgeDays, string membershipType, string displayName)
        {
            string characterAppearanceUrl = $"https://avatar.{Aisaka.Configuration.ReallyBasedUrl}/v1/avatar-fetch?userId={userId}";
            string countryCode = "US";
            string ticket2 = $"{userId}\n{username}\n{characterAppearanceUrl}\n{jobId}\n{dateTime}";
            string ticket2Signature = CreateSignature(ticket2);
            string ticket = $"{dateTime}\n{jobId}\n{userId}\n{userId}\n0\n{accountAgeDays}\nf\n{username.Length}\n{username}\n{membershipType.Length}\n{membershipType}\n{countryCode.Length}\n{countryCode}\n0\n\n{displayName.Length}\n{displayName}";
            string ticketSignature = CreateSignature(ticket);

            string finalTicket = $"{dateTime};{ticket2Signature};{ticketSignature};4";
            return finalTicket;
        }
    }
}
