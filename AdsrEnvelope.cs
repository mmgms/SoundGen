using Godot;
namespace Synth;

public class AdrsEnvelope
{
	public double attackSec;
	public double decaySec;
	public double releaseSec;	
	public double sustainAmplitude;
	public double startAmplitude;

	public AdrsEnvelope(
		double attackMs, double decayMs, double releaseMs, double sustainAmplitude , double startAmplitude = 1)
	{
		this.attackSec = attackMs / 1000;
		this.decaySec = decayMs / 1000;
		this.releaseSec = releaseMs / 1000;
		this.startAmplitude = startAmplitude;
		this.sustainAmplitude = sustainAmplitude;
	}

	public double getValue(double time, double timeOn, double timeOff, bool isOn)
	{
		double amp = 0;
		double releaseAmp = 0;

		if (isOn)
		{
			double lifetime = time - timeOn;
			amp = getAmp(lifetime);
		}
		else
		{
			double lifetime = timeOff - timeOn;

			releaseAmp = getAmp(lifetime);
			amp = ((time - timeOff) / releaseSec) * (0 - releaseAmp) + releaseAmp;
		}
		if (amp <= 0.01)
		{
			amp = 0;
		}
		return amp;

	}

	private double getAmp(double lifetime)
	{
		if (lifetime <= attackSec)
		{
			return lifetime / attackSec * startAmplitude;
		}

		if (lifetime > attackSec && lifetime <= attackSec + decaySec)
		{
			return ((lifetime - attackSec) / decaySec) * (sustainAmplitude - startAmplitude) + startAmplitude;
		}

		if (lifetime > (attackSec + decaySec))
		{
			return sustainAmplitude;
		}

		return 0;
	}
}