
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Godot;

namespace Synth;

public class ExplosionSfx: IInstrument
{
	public AdrsEnvelope envAmplitude;	
	public AdrsEnvelope envFilter;	
	private LowPassFilter lowPassFilter;
	private double vol;
	private double baseFreq = 200;
	private double offsetResFreqPerc = 10;
	public ExplosionSfx(double vol, double sampleRate)
	{
		lowPassFilter = new LowPassFilter(sampleRate, baseFreq);
		this.vol = vol;
		envAmplitude = new AdrsEnvelope(0.0015, 0.5, 0.2, 0.5);
		envFilter = new AdrsEnvelope(0.0015, 0.8, 0.130, 0.0);
	}

	public (double, bool) sound(double time, Note note)
	{
		var finished = false;
		double amp = envAmplitude.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);
		if (amp <= 0 && (time - note.timeStampOn) > 0)
		{
			finished = true;
		}

		var sound = 
			+ 1 * Oscillator.getValue(Oscillator.Type.Noise, note.hz, time - note.timeStampOn);

		double ampFilter = envFilter.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);
		lowPassFilter.updateCoefficients(baseFreq * (1 + offsetResFreqPerc * ampFilter));

		sound = lowPassFilter.process(sound);

		return (sound * amp * vol , finished);
	}
}
public class LaserSfx: IInstrument
{
	public AdrsEnvelope envAmplitude;	
	public AdrsEnvelope envFilter;	
	private LowPassFilter lowPassFilter;
	private double vol;
	private double baseFreq = 200;
	private double offsetResFreqPerc = 50;
	private double qFactor = 1;
	public LaserSfx(double vol, double sampleRate)
	{
		lowPassFilter = new LowPassFilter(sampleRate, baseFreq, qFactor);
		this.vol = vol;
		envAmplitude = new AdrsEnvelope(0.00, 0.65, 0.65, 0.0);
		envFilter = new AdrsEnvelope(0.00, 0.65, 0.65, 0.0);
	}

	public (double, bool) sound(double time, Note note)
	{
		var finished = false;
		double amp = envAmplitude.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);
		if (amp <= 0 && (time - note.timeStampOn) > 0)
		{
			finished = true;
		}

		double ampFilter = envFilter.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);

		var pitchOffset = Mathf.Lerp(1, 8, ampFilter);
		var filterFreq = Mathf.Lerp(baseFreq, 5000, ampFilter);

		var sound = 
			+ 1 * Oscillator.getValue(Oscillator.Type.Square, note.hz * pitchOffset, time - note.timeStampOn);

		lowPassFilter.updateCoefficients(filterFreq, qFactor);

		sound = lowPassFilter.process(sound);

		return (sound * amp * vol , finished);
	}
}