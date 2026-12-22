using Godot;
namespace Synth;
public static class Limiter
{
	
	public static void limitAudio(double[] buffer, double maxAmplitude = 1)
	{
		for (int i = 0; i < buffer.Length; i++)
		{

			var val = buffer[i];

			if (Mathf.Abs(val) > maxAmplitude) 
			{
				buffer[i] = maxAmplitude * Mathf.Sign(val);
			}
		}
	}
}