using Godot;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

using Synth;

public partial class Main : Node2D
{
	public AudioStreamPlayer player;

	private float sampleHz;

	private AudioStreamGeneratorPlayback playback;

	private Compressor compressor;

	public override void _Ready()
	{
		Engine.MaxFps = 60;
		_ = test();
	}


	private double timestep;

	public Syntesizer syntesizer;

	public class Song
	{
		public class NoteInfo
		{
			public double start;
			public double end;
			public double hz;
			public int instrumentId;
		}

		public List<NoteInfo> noteInfos = [];

		public List<int> notesPlaying = [];
		public void addNote(int instrumentid, double start, double duration, double hz)
		{
			var noteInfo = new NoteInfo
			{
				start = start,
				end = start + duration,
				hz = hz,
				instrumentId = instrumentid
			};

			noteInfos.Add(noteInfo);
		}

		public void update(double time, Action<int, double, double, int> playNote, Action<int, double> stopNote)
		{
			foreach (var i in Enumerable.Range(0, noteInfos.Count))
			{
				var note = noteInfos[i];
				if(note.start < time && note.end > time)
				{
					if (!notesPlaying.Contains(i))
					{
						notesPlaying.Add(i);
						playNote(i, time, note.hz, note.instrumentId);
					}
				}
			}

			foreach (var id in notesPlaying)
			{
				var note = noteInfos[id];
				if (note.end > time)
				{
					stopNote(id, time);
				}
			}
			notesPlaying.RemoveAll((x) => noteInfos[x].end > time);
		}
	}

	public Song song;
	private async Task test()
	{
		song = new Song();
		syntesizer = new Syntesizer();
		var bell = new Bell();

		var bellId = syntesizer.addInstrument(bell);

		var notePressDurSec = 0.5f;

		var noteUtils = new NoteUtils();
		var chordProgression = new List<int>(){1, 5, 6, 4};
		chordProgression = new List<int>(){1,6,4,5};
		chordProgression = new List<int>(){6,4,1,5};

		foreach (var i in chordProgression)
		{
			foreach (var (note, octave) in noteUtils.getMajorChord("C", i ))
			{
				song.addNote(bellId, 0, notePressDurSec, noteUtils.getFrequencyPerNote(note, octave));
			}
		}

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

	private double time;

	public void fillBuffer()
	{
		if (playback == null)
		{
			return;
		}
		int framesAvailable = playback.GetFramesAvailable();

		var frames = new double[framesAvailable];

		for (var i=0; i<framesAvailable; i++)
		{
			song.update(time, syntesizer.playNote, syntesizer.stopNote);
			var val = syntesizer.sound(time);
			frames[i] = val;
			time += timestep;
		}

		compressor.update(frames, timestep);

		var framesLR = new Vector2[framesAvailable];

		for (int i=0; i < frames.Length; i++)
		{
			framesLR[i] = Vector2.One * (float)frames[i];
		}
		playback.PushBuffer(framesLR);
	}
}
