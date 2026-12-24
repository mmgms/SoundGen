
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Godot;

namespace Synth;

public class ExplosionSfx: IInstrument
{
	public AdrsEnvelope envAmplitude;	
	public AdrsEnvelope envFilter;	
	private SimpleFilters.Filter filter;
	private double vol;

	private double resonance = 0.3;
	public ExplosionSfx(double vol, double sampleRate)
	{
		filter = new SimpleFilters.Filter(SimpleFilters.Filter.Mode.LowPass, 1, 1);
		this.vol = vol;
		envAmplitude = new AdrsEnvelope(0, 0.4, 0.4, 0.65);
		envFilter = new AdrsEnvelope(0, 0.4, 0.0, 0.0);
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
			 1 * Oscillator.getValue(Oscillator.Type.Noise, 0, time - note.timeStampOn);

		double ampFilter = envFilter.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);

		var filterCutoff = Mathf.Lerp(0.1, 0.9, ampFilter);
		filter.updateParameters(filterCutoff, resonance);

		sound = filter.process(sound);

		sound = Limiter.limit(sound, 0.5);

		return (sound * amp * vol , finished);
	}
}
public class LaserSfx: IInstrument
{
	public AdrsEnvelope envAmplitude;	
	public AdrsEnvelope envFilter;	
	private SVF.LowPassFilter lowPassFilter;
	private double vol;
	private double baseFreq = 200;
	private double qFactor = 1;
	private Action<String, double, Color> pushDebugSample;
	public LaserSfx(double vol, double sampleRate, Action<String, double, Color> pushDebugSample)
	{
		lowPassFilter = new SVF.LowPassFilter(sampleRate, baseFreq, qFactor);
		this.vol = vol;
		envAmplitude = new AdrsEnvelope(0.02, 0.6, 0, 0.0);
		envFilter = new AdrsEnvelope(0.02, 0.3, 0, 0.0);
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
		double filterFreq = Mathf.Lerp(baseFreq, 10000, ampFilter);

		pushDebugSample("pitchOffset", filterFreq/10000, Colors.Red);

		var sound = 
			+ Oscillator.getValue(Oscillator.Type.Square, note.hz * pitchOffset, time - note.timeStampOn);

		lowPassFilter.updateCoefficients(filterFreq, qFactor);

		sound = lowPassFilter.process(sound);

		return (sound * amp * vol , finished);
	}
}