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
			public double duration;
			public double hz;
			public int instrumentId;
		}

		public class NoteCommand
		{
			public enum Type {Play, Stop}
			public Type type;
			public double timestamp;
			public double duration;
			public double hz;
			public int instrument;

		}

		public List<NoteInfo> noteInfos = [];

		public List<NoteCommand> noteCommands = [];

		public Action<NoteCommand> executeCommand;

		public Song(Action<NoteCommand> executeCommandAction)
		{
			executeCommand = executeCommandAction;
		}

		public void addNote(int instrumentid, double start, double duration, double hz)
		{
			var noteInfo = new NoteInfo
			{
				start = start,
				duration = duration,
				hz = hz,
				instrumentId = instrumentid
			};

			noteInfos.Add(noteInfo);
		}

		public void commit()
		{
			foreach (var note in noteInfos)
			{
				noteCommands.Add(new NoteCommand
				{
					type = NoteCommand.Type.Play,
					timestamp = note.start,
					duration = note.duration,
					hz = note.hz,
					instrument = note.instrumentId
				});

				noteCommands.Add(new NoteCommand
				{
					type = NoteCommand.Type.Stop,
					timestamp = note.start + note.duration - 0.001,
					hz = note.hz,
					instrument = note.instrumentId
				});
			}

			noteCommands.Sort((a, b) =>
			{
				if (a.timestamp > b.timestamp)
				{
					return 1;
				}
				if (b.timestamp > a.timestamp)
				{
					return -1;
				}
				return 0;
			});

			foreach (var comm in noteCommands)
			{
				GD.Print($"{comm.type}, {comm.hz}, {comm.timestamp}, {comm.duration}");
			}
		}

		private int currCommIdx = 0;
		public void update(double time)
		{
			if (currCommIdx >= noteCommands.Count)
			{
				return;
			}

			while (true)
			{
				if (noteCommands[currCommIdx].timestamp <= time)
				{
					executeCommand(noteCommands[currCommIdx]);
				}
				else
				{
					break;
				}
				currCommIdx += 1;
				if (currCommIdx >= noteCommands.Count)
				{
					break;
				}
			}

		}
	}

	public Song song;
	private async Task test()
	{
		song = new Song((comm) =>
		{
			if (comm.type == Song.NoteCommand.Type.Play)
			{
				syntesizer.playNote(comm.hz, comm.timestamp, comm.duration, comm.instrument);
			}
			else
			{
				syntesizer.stopNote(comm.hz, comm.instrument, comm.timestamp);
			}
		});
		syntesizer = new Syntesizer();
		var bell = new Bell(0.2);

		var bellId = syntesizer.addInstrument(bell);

		var notePressDurSec = 0.7f;

		var noteUtils = new NoteUtils();
		var chordProgression = new List<int>(){1, 5, 6, 4};

		foreach (var i in Enumerable.Range(0, chordProgression.Count))
		{
			var chord = chordProgression[i];
			foreach (var (note, octave) in noteUtils.getMajorChord("C", chord ))
			{
				var hz = noteUtils.getFrequencyPerNote(note, octave);
				song.addNote(bellId, i*notePressDurSec, notePressDurSec, hz);
			}
		}
		song.commit();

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
			song.update(time);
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
