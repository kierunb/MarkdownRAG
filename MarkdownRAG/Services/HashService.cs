using System.Security.Cryptography;
using System.Text;

namespace MarkdownRAG.Services;

public static class HashService
{
    public static string ComputeHash(string inputString)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(inputString)));
    }
}
