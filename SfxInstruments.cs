
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Godot;

namespace Synth;

public class ExplosionSfx: IInstrument
{
	public AdrsEnvelope envAmplitude;	
	private SimpleFilters.Filter filter;
	private double vol;
	private double baseCutoff;

	private double resonance = 0.3;
	public ExplosionSfx(double vol, double sampleRate)
	{
		baseCutoff = 0.05;
		filter = new SimpleFilters.Filter(SimpleFilters.Filter.Mode.LowPass, baseCutoff, resonance);
		this.vol = vol * 16;
		envAmplitude = new AdrsEnvelope(0, 0.4, 0.9, 0.65);
	}

	public (double, bool) sound(double time, Note note)
	{
		var finished = false;
		double envAmp = envAmplitude.getValue(time, note.timeStampOn, note.timeStampOff, note.isOn);
		if (envAmp <= 0 && (time - note.timeStampOn) > 0)
		{
			finished = true;
		}

		var sinW = Oscillators.getValue(Oscillators.Type.Sine, note.hz/4, time - note.timeStampOn);

		var noise = Oscillators.getValue(Oscillators.Type.Noise, 0, time - note.timeStampOn); 
		var noisePerc = 0.9;
		var sound = 
			 + noisePerc * noise +
			 (1- noisePerc) * sinW;

		sound = filter.process(sound);

		sound = Limiter.limit(sound, 0.09) * 1.5;

		return (sound * envAmp * vol , finished);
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
			+ Oscillators.getValue(Oscillators.Type.Square, note.hz * pitchOffset, time - note.timeStampOn);

		lowPassFilter.updateCoefficients(filterFreq, qFactor);

		sound = lowPassFilter.process(sound);

		return (sound * amp * vol , finished);
	}
}

public class EngineSfx: IInstrument
{
	public AdrsEnvelope envAmplitude;	
	public AdrsEnvelope envFilter;	
	private SVF.LowPassFilter lowPassFilter;
	private SimpleFilters.Filter noiseFilter;
	private double vol;
	private double baseFreq = 500;
	private double qFactor = 1;
	private Action<String, double, Color> pushDebugSample;
	public EngineSfx(double vol, double sampleRate, Action<String, double, Color> pushDebugSample)
	{
		lowPassFilter = new SVF.LowPassFilter(sampleRate, baseFreq, qFactor);

		noiseFilter = new SimpleFilters.Filter(SimpleFilters.Filter.Mode.LowPass, 0.2, 0);
		this.vol = vol;
		envAmplitude = new AdrsEnvelope(0.0, 0, 0.5, 1.0);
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

		var pw = 0.1;
		var noteDiv = 24;
		var cylinders = 
			+ Oscillators.getValueSquare(note.hz / noteDiv, time - note.timeStampOn, pw, 0)
			+ Oscillators.getValueSquare(note.hz / noteDiv, time - note.timeStampOn, pw, Mathf.Pi)
			+ Oscillators.getValueSquare(note.hz / noteDiv, time - note.timeStampOn, pw, Mathf.Pi/2);

		cylinders = 0.5 + cylinders;
		cylinders = lowPassFilter.process(cylinders);

		var noise = Oscillators.getValue(Oscillators.Type.Noise, 0, 0);

		noise = noiseFilter.process(noise);
		// noise = 1;
		var sound = cylinders * noise;

		// sound = lowPassFilter.process(sound);

		return (sound * amp * vol , finished);
	}

}