
using System.Diagnostics;
using Godot;

namespace Synth;

public class Bell: IInstrument
{
	public AdrsEnvelope env;	
	public double vol;

	public Bell(double vol = 1)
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
			+ 1 * Oscillator.getValue(Oscillator.Type.Sine, note.hz, time - note.timeStampOn, 5, 0.001)
			+ 0.5 * Oscillator.getValue(Oscillator.Type.Sine, note.hz * 2, time - note.timeStampOn)
			+ 0.25 * Oscillator.getValue(Oscillator.Type.Sine, note.hz * 4, time - note.timeStampOn);
		return (sound * amp * vol , finished);


	}
}