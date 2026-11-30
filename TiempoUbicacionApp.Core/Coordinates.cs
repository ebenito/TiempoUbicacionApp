using System.Globalization;
using System.Text.RegularExpressions;

namespace TiempoUbicacionApp.Core;

public static class Coordinates
{
	public static bool TryParseCoordinate(string input, out double value)
	{
		value = 0;
		if (string.IsNullOrWhiteSpace(input))
			return false;

		var s = input.Trim();
		s = Regex.Replace(s, @"\b(norte)\b", "N", RegexOptions.IgnoreCase);
		s = Regex.Replace(s, @"\b(sur)\b", "S", RegexOptions.IgnoreCase);
		s = Regex.Replace(s, @"\b(este)\b", "E", RegexOptions.IgnoreCase);
		s = Regex.Replace(s, @"\b(oeste)\b", "W", RegexOptions.IgnoreCase);
		s = Regex.Replace(s, @"\bO\b", "W", RegexOptions.IgnoreCase);

		if (s.Count(c => c == '.') >= 2)
			s = s.Replace('.', ' ');

		s = s.Replace('°', ' ')
			 .Replace('º', ' ')
			 .Replace(':', ' ')
			 .Replace("''", " ")
			 .Replace("″", " ")
			 .Replace("′", " ")
			 .Replace("\u201c", " ")
			 .Replace("\u201d", " ")
			 .Replace("\"", " ")
			 .Replace("'", " ");

		var dirMatch = Regex.Match(s, @"\b([NSEW])\b", RegexOptions.IgnoreCase);
		var dir = dirMatch.Success ? char.ToUpper(dirMatch.Value[0]) : '\0';

		var numbersOnly = Regex.Replace(s, @"[A-Za-z]", " ");
		var matches = Regex.Matches(numbersOnly, @"-?\d+(\.\d+)?");
		var nums = matches
			.Select(m => double.Parse(m.Value, CultureInfo.InvariantCulture))
			.ToArray();

		if (nums.Length == 0)
		{
			var commaNormalized = input.Replace(',', '.');
			if (double.TryParse(commaNormalized, NumberStyles.Float,
				CultureInfo.InvariantCulture, out var decimalValue))
			{
				value = decimalValue;
				return true;
			}

			return false;
		}

		var result = nums.Length switch
		{
			1 => nums[0],
			2 => nums[0] + nums[1] / 60.0,
			_ => nums[0] + nums[1] / 60.0 + nums[2] / 3600.0
		};

		if ((dir == 'S' || dir == 'W') && result > 0)
			result = -result;

		value = result;
		return true;
	}

	public static string? GetGoogleMapsUrl(string latStr, string lonStr, int zoom = 15, bool isEmbedded = true)
	{
		if (!TryParseCoordinate(latStr, out var lat) ||
			!TryParseCoordinate(lonStr, out var lon))
			return null;

		var latText = lat.ToString("G", CultureInfo.InvariantCulture);
		var lonText = lon.ToString("G", CultureInfo.InvariantCulture);

		return isEmbedded
			? $"https://maps.google.com/maps?q={latText},{lonText}&t=&z={zoom}&ie=UTF8&iwloc=&output=embed"
			: $"https://www.google.com/maps?q={latText},{lonText}&z={zoom}&ie=UTF8&iwloc=";
	}

	public static string? GetOSMEmbedUrl(string latStr, string lonStr, int zoom = 15)
	{
		if (!TryParseCoordinate(latStr, out var lat) ||
			!TryParseCoordinate(lonStr, out var lon))
			return null;

		var latText = lat.ToString("G", CultureInfo.InvariantCulture);
		var lonText = lon.ToString("G", CultureInfo.InvariantCulture);
		const double offset = 0.005;
		var bbox = $"{(lon - offset).ToString(CultureInfo.InvariantCulture)}%2C" +
				   $"{(lat - offset).ToString(CultureInfo.InvariantCulture)}%2C" +
				   $"{(lon + offset).ToString(CultureInfo.InvariantCulture)}%2C" +
				   $"{(lat + offset).ToString(CultureInfo.InvariantCulture)}";

		return $"https://www.openstreetmap.org/export/embed.html?bbox={bbox}&layer=mapnik&marker={latText}%2C{lonText}";
	}

	public static string DecimalToDms(double coordinate, bool isLatitude)
	{
		var degrees = (int)Math.Abs(coordinate);
		var minutesDouble = (Math.Abs(coordinate) - degrees) * 60;
		var minutes = (int)minutesDouble;
		var seconds = (int)((minutesDouble - minutes) * 60);

		var direction = isLatitude
			? (coordinate >= 0 ? "N" : "S")
			: (coordinate >= 0 ? "E" : "O");

		return $"{degrees}°{minutes}'{seconds}\" {direction}";
	}
}
