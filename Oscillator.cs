using System;
using System.Linq;
using Godot;
using static Godot.Mathf;

namespace Synth;
public static class Oscillator
{
	
	public enum Type {Sine, Square, Triangle, SawAnalog, SawDig, Noise}

	//between 0 and 1
	public static double getValue(Type type, double hz, double time, double lfoHz = 0, double lfoAmpl = 0, int sawFreq=50)
	{
		double freq = Tau * hz * time + lfoAmpl * hz * (Sin(Tau * lfoHz * time));
		switch(type)
		{
			case Type.Sine:
			return Sin(freq);
			case Type.Square:
			return Sin(freq) > 0 ? 1f : -1f;
			case Type.Triangle:
			return Asin(Sin(freq)) * (2f / Pi);
			case Type.SawAnalog:
				{
					double val = 0;
					foreach (var i in Enumerable.Range(1, sawFreq))
					{
						val += Sin(i*freq)/i;
					}
					return val  * 2f /Pi;
				}
			case Type.SawDig:
			return (2f / Pi) * hz * Pi * PosMod(time, 1/hz) - Pi/2f;
			case Type.Noise:
			return 2f * Random.Shared.NextSingle() - 1f;

		}
		return 0;
	}


}