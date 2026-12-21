using Godot;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

public partial class Main : Node2D
{
	public AudioStreamPlayer player;

	private float sampleHz;
	private float pulseHz = 440.0f;

	private AudioStreamGeneratorPlayback playback;

	private AdrsEnvelope adrsEnvelope;
	private Compressor compressor;

	public override void _Ready()
	{
		Engine.MaxFps = 60;
		_ = test();
	}

	private List<Note> notes;
	private List<Chord> chords;

	private float timestep;

	private async Task test()
	{
		var notePressDurSec = 0.5f;
		notes = [];
		chords = new List<Chord>();

		var noteUtils = new NoteUtils();
		var chordProgression = new List<int>(){1, 5, 6, 4};
		chordProgression = new List<int>(){1,6,4,5};
		chordProgression = new List<int>(){6,4,1,5};

		foreach (var i in chordProgression)
		{
			var chord = new Chord();
			foreach (var (note, octave) in noteUtils.getMajorChord("C", i ))
			{
				
				Console.Write(note);
				chord.notes.Add(new Note
				{
					pulseHz = noteUtils.getFrequencyPerNote(note, octave)
				});
				notes.Add(chord.notes.Last());
			}
			chords.Add(chord);
			Console.WriteLine();
		}

		adrsEnvelope = new AdrsEnvelope(63, 200, 200, 0.5f);

		compressor = new Compressor();

		player = new AudioStreamPlayer();
		
		AddChild(player);
		var generator = new AudioStreamGenerator();
		generator.BufferLength = 0.1f;
		player.Stream = generator;

		sampleHz = generator.MixRate;
		timestep = 1f/sampleHz;
		player.Play();

		playback = (AudioStreamGeneratorPlayback)player.GetStreamPlayback();

		foreach (var chord in chords)
		{
			chord.setPressed(true);
			await Task.Delay((int)(notePressDurSec * 1000));
			chord.setPressed(false);
		}
	}

	public override void _Process(double delta)
	{
		process((float)delta);
	}

	public void process(float delta)
	{
		fillBuffer();		
		DebugDraw2D.SetText("targetReduction", compressor.targetReductionDb.ToString());
		DebugDraw2D.SetText("smoothedReductionDb", compressor.smoothedReductionDb.ToString());
	}
	public class Chord
	{
		public List<Note> notes = [];
		public void setPressed(bool val)
		{
			notes.ForEach((x) => x.setPressed(val));
		}
	}

	public class Note
	{
		public float pressedTime;
		public float releasedTime;

		public bool isPressed;

		public float pulseHz;

		public double phase = 0;

		public void setPressed(bool val)
		{
			pressedTime = 0;
			releasedTime = 0;
			phase = 0;
			isPressed = val;
		}

	}

	public void fillBuffer()
	{
		if (playback == null)
		{
			return;
		}
		int framesAvailable = playback.GetFramesAvailable();

		var frames = new float[framesAvailable];

		var waveAmpl = 0.1f; 

		for (var i=0; i<framesAvailable; i++)
		{
			var val = 0f;
			foreach (var note in notes)
			{
				if (note.isPressed)
				{
					note.pressedTime += timestep;
				}
				else
				{
					note.releasedTime += timestep;
				}
				var mod = adrsEnvelope.evaluate(note.pressedTime, note.releasedTime, note.isPressed);

				val += getSineWave(waveAmpl, note.pulseHz, sampleHz, ref note.phase) * mod;
			}			
			frames[i] = val;
		}
		
		compressor.update(frames, timestep);

		var framesLR = new Vector2[framesAvailable];

		for (int i=0; i < frames.Length; i++)
		{
			framesLR[i] = Vector2.One * frames[i];
		}
		playback.PushBuffer(framesLR);
	}


	public class Compressor
	{
		public float thresholdDB;
		public float smoothWidthDb;
		public float ratio;
		public float targetReductionDb;
		public float smoothedReductionDb;
		private float decaySpeed = 1;
		private float attackSpeed = 1;

		public Compressor(float thresholdDB = -10, float smoothWidthDb = 10, float ratio = 3)
		{
			this.thresholdDB = thresholdDB;
			this.smoothWidthDb = smoothWidthDb;
			this.ratio = ratio;
		}
		public float applyVolumeCurve(float inputDb, float thresholdDB, float smoothWidthDb, float ratio)
		{
			float curveStartDb = thresholdDB - smoothWidthDb/2;
			float excess = inputDb - curveStartDb;

			if (excess <= 0) return inputDb;

			if (excess > smoothWidthDb) return thresholdDB + (inputDb - thresholdDB) / ratio;

			float outputAtEndOfWindow = thresholdDB + smoothWidthDb / (2 * ratio);
			float smoothT = excess /smoothWidthDb;
			
			return quadraticBezier1d(curveStartDb, thresholdDB, outputAtEndOfWindow, smoothT);
		}

		static float quadraticBezier1d(float a, float b, float c, float t)
		{
			return t * t * (a - 2 * b + c) + t * 2 * (b - a) + a;
		}

		public void update(float[] buffer, float timestep)
		{
			for (int i=0; i<buffer.Length; i++)
			{
				var val = buffer[i];
				if(val == 0)
				{
					continue;
				}

				float inputDb = signedAmplitudeToDb(val);
				float reductionDb = inputDb - applyVolumeCurve(inputDb, thresholdDB, smoothWidthDb, ratio);
				targetReductionDb = Mathf.Max(targetReductionDb, Mathf.Max(0, reductionDb));

				targetReductionDb -= targetReductionDb * timestep * decaySpeed;
				smoothedReductionDb += (targetReductionDb - smoothedReductionDb) * timestep * attackSpeed;

				float outputDb = inputDb - smoothedReductionDb;
				buffer[i] = dbToAmplitude(outputDb) * Mathf.Sign(val);
			}
		}

		public static float signedAmplitudeToDb(float amp) => 10 * MathF.Log10(amp * amp); 
		public static float dbToAmplitude(float db) => MathF.Pow(10, db / 20); 
	}

	public void limitAudio(float[] buffer)
	{
		for (int i = 0; i < buffer.Length; i++)
		{
			const float MaxAmplitude = 0.9f;

			var val = buffer[i];

			if (Mathf.Abs(val) > MaxAmplitude)
			{
				buffer[i] = MaxAmplitude * Mathf.Sign(val);
			}
		}
	}

	public static void fillSineWave(float amplitude, float pulseHz, float sampleHz,  float[] buffer, ref double phase)
	{
		float increment = pulseHz / sampleHz;
		int framesAvailable = buffer.Length;
		for (int i=0; i < framesAvailable; i++)
		{
			buffer[i] = (float)Mathf.Sin(phase* Mathf.Tau) * amplitude;
			phase = Mathf.PosMod(phase + increment, 1.0f);
		}
	}

	public static float getSineWave(float amplitude, float pulseHz, float sampleHz, ref double phase)
	{
		float increment = pulseHz / sampleHz;
		var val = (float)Mathf.Sin(phase* Mathf.Tau) * amplitude;
		phase = Mathf.PosMod(phase + increment, 1.0f);
		return val;
	}
	public static float getSawWave(float amplitude, float pulseHz, float sampleHz, ref double phase)
	{
		float increment = pulseHz / sampleHz;
		var val = 2 * (float)(phase - Mathf.Floor(0.5f + phase)) * amplitude;
		phase = Mathf.PosMod(phase + increment, 1.0f);
		return val;
	}
	public static float getSquareWave(float amplitude, float pulseHz, float sampleHz, ref double phase)
	{
		float increment = pulseHz / sampleHz;
		var val = (float)Mathf.Sign(Mathf.Sin(phase * Mathf.Tau)) * amplitude;
		phase = Mathf.PosMod(phase + increment, 1.0f);
		return val;
	}

	public static void fillWhiteNoise(Random random, float[] buffer)
	{
		int framesAvailable = buffer.Length;
		for (int i=0; i < framesAvailable; i++)
		{
			buffer[i] = random.NextSingle() * 2 - 1;
		}
	}

}
