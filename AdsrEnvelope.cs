using Godot;

public class AdrsEnvelope
{
	public float attackSec;
	public float decaySec;
	public float releaseSec;	
	public float sustainPerc;

	public Curve attackCurve=null;
	public Curve decayCurve=null;
	public Curve releaseCurve=null;


	public AdrsEnvelope(
		float attackMs, float decayMs, float releaseMs, float sustainPerc = 0.25f,
		Curve attackCurve = null,
		Curve decayCurve = null,
		Curve releaseCurve = null)
	{
		this.attackSec = attackMs / 1000;
		this.decaySec = decayMs / 1000;
		this.releaseSec = releaseMs / 1000;
		this.sustainPerc = sustainPerc;
		this.attackCurve = attackCurve;
		this.decayCurve = decayCurve;
		this.releaseCurve = releaseCurve;
		if (attackCurve == null)
		{
			this.attackCurve = getLinearPreset(Vector2.Zero, Vector2.One);
		}
		if (decayCurve == null)
		{
			this.decayCurve = getLinearPreset(Vector2.Zero, Vector2.One);
		}
		if (releaseCurve == null)
		{
			this.releaseCurve = getLinearPreset(Vector2.Zero, Vector2.One);
		}
	}

	private static Curve getLinearPreset(Vector2 start, Vector2 end)
	{
		var curve = new Curve();
		curve.AddPoint(start);
		curve.AddPoint(end);
		curve.SetPointRightMode(0, Curve.TangentMode.Linear);
		curve.SetPointLeftMode(1, Curve.TangentMode.Linear);
		return curve;
	}

	public float evaluate(float pressedTime, float releasedTime, bool isPressed)
	{

		var value =  attackCurve.SampleBaked(pressedTime /attackSec);
		var decayTimer = Mathf.Max(0, pressedTime - attackSec) + releasedTime;

		value *= 1-decayCurve.SampleBaked(decayTimer/decaySec);

		if (!isPressed)
		{
			value *= 1 - releaseCurve.SampleBaked(releasedTime / releaseSec);
		}

		return value;
	}
}