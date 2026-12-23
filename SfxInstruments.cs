
using System.Collections.Generic;
using System.Diagnostics;
using Godot;

namespace Synth;

public class TestFilter: IInstrument
{

	public AdrsEnvelope env;	
	private LowPassFilter lowPassFilter;
	private double vol;
	public TestFilter(double vol, double sampleRate)
	{
		lowPassFilter = new LowPassFilter(2000, sampleRate);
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
			+ 1 * Oscillator.getValue(Oscillator.Type.Noise, note.hz, time - note.timeStampOn);

		sound = lowPassFilter.process(sound);

		return (sound * amp * vol , finished);
	}
}