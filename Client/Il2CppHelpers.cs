using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace MasteryCamo.Client
{
    internal static class JsonHelper
    {
        public static readonly JsonSerializerOptions ReadOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString
        };

        public static readonly JsonSerializerOptions WriteIndentedOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        public static readonly JsonSerializerOptions WriteCompactOptions = new JsonSerializerOptions
        {
            WriteIndented = false,
            PropertyNameCaseInsensitive = true
        };

        public static string Serialize<T>(T value, bool indented = false)
        {
            return JsonSerializer.Serialize(value, indented ? WriteIndentedOptions : WriteCompactOptions);
        }

        public static T Deserialize<T>(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return default;

            return JsonSerializer.Deserialize<T>(json, ReadOptions);
        }
    }

    internal static class Il2CppCast
    {
        public static T TryAs<T>(Il2CppObjectBase obj) where T : Il2CppObjectBase
        {
            return obj != null ? obj.TryCast<T>() : null;
        }

        public static bool Is<T>(Il2CppObjectBase obj) where T : Il2CppObjectBase
        {
            return obj != null && obj.TryCast<T>() != null;
        }

        public static bool IsSameNativeObject(Il2CppObjectBase a, Il2CppObjectBase b)
        {
            if (a == null || b == null)
                return false;

            return a.Pointer != IntPtr.Zero && a.Pointer == b.Pointer;
        }

        public static bool LoadImageBytes(Texture2D tex, byte[] bytes, bool markNonReadable)
        {
            if (tex == null || bytes == null || bytes.Length == 0)
                return false;

            Il2CppStructArray<byte> il2cppBytes = bytes;
            bool ok = ImageConversion.LoadImage(tex, il2cppBytes);
            if (ok && markNonReadable)
                tex.Apply(false, true);
            return ok;
        }

        public static byte[] EncodePngBytes(Texture2D tex)
        {
            if (tex == null)
                return Array.Empty<byte>();

            Il2CppStructArray<byte> png = ImageConversion.EncodeToPNG(tex);
            return png != null ? (byte[])png : Array.Empty<byte>();
        }
    }
}
