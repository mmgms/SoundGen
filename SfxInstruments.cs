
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
	private double offsetResFreqPerc = 20;
	public ExplosionSfx(double vol, double sampleRate)
	{
		lowPassFilter = new LowPassFilter(sampleRate, baseFreq);
		this.vol = vol;
		envAmplitude = new AdrsEnvelope(0.0015, 0.5, 0.0, 0.0);
		envFilter = new AdrsEnvelope(0.0015, 0.3, 0.0, 0.0);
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
	private double qFactor = 1;
	private Action<String, double, Color> pushDebugSample;
	public LaserSfx(double vol, double sampleRate, Action<String, double, Color> pushDebugSample)
	{
		lowPassFilter = new LowPassFilter(sampleRate, baseFreq, qFactor);
		this.vol = vol;
		envAmplitude = new AdrsEnvelope(0.00, 0.3, 0, 0.0);
		envFilter = new AdrsEnvelope(0.00, 0.3, 0, 0.0);
		this.pushDebugSample = pushDebugSample;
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

		double pitchOffset = Mathf.Lerp(1, 4, amp);
		pushDebugSample("pitchOffset", ampFilter, Colors.Red);
		double filterFreq = Mathf.Lerp(baseFreq, 10000, ampFilter);

		var sound = 
			+ Oscillator.getValue(Oscillator.Type.Square, note.hz * pitchOffset, time - note.timeStampOn);

		lowPassFilter.updateCoefficients(filterFreq, qFactor);

		sound = lowPassFilter.process(sound);

		return (sound * amp * vol , finished);
	}
}