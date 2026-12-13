using System;
using System.Globalization;
using System.Text;

namespace Punkim;

internal static class JsonUtil
{
	public static string Escape(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		StringBuilder builder = new StringBuilder(text.Length + 16);
		foreach (char c in text)
		{
			switch (c)
			{
			case '"':
				builder.Append("\\\"");
				break;
			case '\\':
				builder.Append("\\\\");
				break;
			case '\n':
				builder.Append("\\n");
				break;
			case '\r':
				builder.Append("\\r");
				break;
			case '\t':
				builder.Append("\\t");
				break;
			default:
				if (c < ' ')
				{
					builder.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
				}
				else
				{
					builder.Append(c);
				}
				break;
			}
		}
		return builder.ToString();
	}

	public static string Iso(DateTime utc)
	{
		return utc.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
	}
}
