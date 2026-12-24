
using System.Collections.Generic;
using System.Diagnostics;
using Godot;

namespace Synth;
public class AdsrSamplerCache
{
	private Dictionary<double, double> adsrPrevAmpPerHz = [];
	private AdrsEnvelope env;
	public AdsrSamplerCache(AdrsEnvelope env)
	{
		this.env = env;
	}

	public (double, bool) getValue(double time, Note note)
	{
		var finished = false;
		var isOnAttackPhase = (time - note.timeStampOn) < env.attackSec;
		double prevAmp = 0;
		if (isOnAttackPhase)
		{
			if (adsrPrevAmpPerHz.TryGetValue(note.hz, out double value))
			{
				prevAmp = value;
			}
		}

		double amp = env.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn, prevAmp);
		if (amp <= 0 && (time - note.timeStampOn) > 0)
		{
			adsrPrevAmpPerHz.Remove(note.hz);
			finished = true;
		}
		if (!note.isOn)
		{
			adsrPrevAmpPerHz[note.hz] = amp;
		}
		return (amp, finished);
	}
}

public class Bell: IInstrument
{
	public AdrsEnvelope env;	
	public double vol;
	public Bell(double vol = 1)
	{
		this.vol = vol;
		env = new AdrsEnvelope(0.01, 1.0, 1.0, 0.0);
	}
	public (double, bool) sound(double time, Note note)
	{
		var finished = false;
		double amp = env.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);
		if (amp <= 0 && (time - note.timeStampOn) > 0)
		{
			finished = true;
		}

		var sound = 
			+ 1 * Oscillators.getValue(Oscillators.Type.Sine, note.hz, time - note.timeStampOn, 5, 0.001)
			+ 0.5 * Oscillators.getValue(Oscillators.Type.Sine, note.hz * 2, time - note.timeStampOn)
			+ 0.25 * Oscillators.getValue(Oscillators.Type.Sine, note.hz * 4, time - note.timeStampOn);
		return (sound * amp * vol , finished);
	}
}
public class Bell8: IInstrument
{
	public AdrsEnvelope env;	
	public double vol;
	public Bell8(double vol = 1)
	{
		this.vol = vol;
		env = new AdrsEnvelope(0.01, 0.5, 1.0, 0.8);
	}
	public (double, bool) sound(double time, Note note)
	{

		var finished = false;
		double amp = env.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);
		if (amp <= 0 && (time - note.timeStampOn) > 0)
		{
			finished = true;
		}
		var sound = 
			+ 1 * Oscillators.getValue(Oscillators.Type.Square, note.hz, time - note.timeStampOn, 5, 0.001)
			+ 0.5 * Oscillators.getValue(Oscillators.Type.Sine, note.hz * 2, time - note.timeStampOn)
			+ 0.25 * Oscillators.getValue(Oscillators.Type.Sine, note.hz * 4, time - note.timeStampOn);
		return (sound * amp * vol , finished);
	}
}
public class Harmonica: IInstrument
{
	public AdrsEnvelope env;	
	public double vol;
	public Harmonica(double vol = 0.3)
	{
		this.vol = vol;
		env = new AdrsEnvelope(0.0, 1.0, 0.1, 0.95);
	}
	public (double, bool) sound(double time, Note note)
	{
		var finished = false;
		double amp = env.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);
		if (amp <= 0 && (time - note.timeStampOn) > 0)
		{
			finished = true;
		}

		var sound = 
			+ 1 * Oscillators.getValue(Oscillators.Type.SawAnalog, note.hz/2, time - note.timeStampOn, 5, 0.001)
			+ 1 * Oscillators.getValue(Oscillators.Type.Square, note.hz, time - note.timeStampOn, 5, 0.001)
			+ 0.5 * Oscillators.getValue(Oscillators.Type.Square, note.hz * 2, time - note.timeStampOn)
			+ 0.05 * Oscillators.getValue(Oscillators.Type.Noise, note.hz * 4, time - note.timeStampOn);
		return (sound * amp * vol , finished);
	}
}


public class DrumKick: IInstrument
{
	public AdrsEnvelope env;	
	public double vol;
	public double maxLifetime;

	public DrumKick(double vol = 1)
	{
		this.vol = vol;
		env = new AdrsEnvelope(0.01, 0.15, 0.0, 0.0);
		maxLifetime = 1.5;
	}
	public (double, bool) sound(double time, Note note)
	{
		var finished = false;
		double amp = env.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);
		if (maxLifetime > 0 && (time - note.timeStampOn) > maxLifetime)
		{
			finished = true;
		}

		var sound = 
			+ 0.99 * Oscillators.getValue(Oscillators.Type.Sine, note.hz, time - note.timeStampOn, 1, 1)
			+ 0.01 * Oscillators.getValue(Oscillators.Type.Noise, 0, time - note.timeStampOn);
		return (sound * amp * vol , finished);


	}
}

public class DrumSnare: IInstrument
{
	public AdrsEnvelope env;	
	public double vol;
	public double maxLifetime;

	public DrumSnare(double vol = 1)
	{
		this.vol = vol;
		env = new AdrsEnvelope(0.0, 0.2, 0.0, 0.0);
		maxLifetime = 1.0;
	}
	public (double, bool) sound(double time, Note note)
	{
		var finished = false;
		double amp = env.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);
		if (maxLifetime > 0 && (time - note.timeStampOn) > maxLifetime)
		{
			finished = true;
		}

		var sound = 
			+ 0.5 * Oscillators.getValue(Oscillators.Type.Sine, note.hz, time - note.timeStampOn, 0.5, 1)
			+ 0.5 * Oscillators.getValue(Oscillators.Type.Noise, 0, time - note.timeStampOn);
		return (sound * amp * vol , finished);


	}

}
public class DrumHiHat: IInstrument
{
	public AdrsEnvelope env;	
	public double vol;
	public double maxLifetime;

	public DrumHiHat(double vol = 0.5)
	{
		this.vol = vol;
		env = new AdrsEnvelope(0.01, 0.05, 0.0, 0.0);
		maxLifetime = 1.0;
	}
	public (double, bool) sound(double time, Note note)
	{
		var finished = false;
		double amp = env.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);
		if (maxLifetime > 0 && (time - note.timeStampOn) > maxLifetime)
		{
			finished = true;
		}

		var sound = 
			+ 0.1 * Oscillators.getValue(Oscillators.Type.Square, note.hz, time - note.timeStampOn, 1.5, 1)
			+ 0.9 * Oscillators.getValue(Oscillators.Type.Noise, 0, time - note.timeStampOn);
		return (sound * amp * vol , finished);


	}

}