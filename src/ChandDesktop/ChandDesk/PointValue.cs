using System;

namespace ChandDesk;

public class PointValue
{
	public DateTime Time;

	public double Value;

	public PointValue(DateTime t, double v)
	{
		Time = t;
		Value = v;
	}
}
