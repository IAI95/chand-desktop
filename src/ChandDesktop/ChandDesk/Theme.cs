using System.Windows.Media;

namespace ChandDesk;

public static class Theme
{
	public static bool Light;

	public static string Bg
	{
		get
		{
			if (!Light)
			{
				return "#10151E";
			}
			return "#F3F5F8";
		}
	}

	public static string Panel
	{
		get
		{
			if (!Light)
			{
				return "#19212D";
			}
			return "#FFFFFF";
		}
	}

	public static string Raised
	{
		get
		{
			if (!Light)
			{
				return "#222D3B";
			}
			return "#E9EDF3";
		}
	}

	public static string Border
	{
		get
		{
			if (!Light)
			{
				return "#303C4C";
			}
			return "#DCE2EA";
		}
	}

	public static string Text
	{
		get
		{
			if (!Light)
			{
				return "#EAF0F7";
			}
			return "#182330";
		}
	}

	public static string Muted
	{
		get
		{
			if (!Light)
			{
				return "#98A9BC";
			}
			return "#596A7C";
		}
	}

	public static string Accent
	{
		get
		{
			if (!Light)
			{
				return "#50D6B0";
			}
			return "#167C6C";
		}
	}

	public static Brush B(string hex)
	{
		return (Brush)new BrushConverter().ConvertFromString(hex);
	}
}
