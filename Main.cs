using Godot;
using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

using Synth;
using System.Collections.Generic;

public partial class Main : Node2D
{
	public AudioStreamPlayer player;

	private float sampleHz;

	private AudioStreamGeneratorPlayback playback;

	private Compressor compressor;

	public override void _Ready()
	{
		font = new SystemFont();
		Engine.MaxFps = 60;
		setupAudioStreamPlayer();
		_ = testSfx();
	}


	private double timestep;

	public Syntesizer syntesizer;

	public Song song;

	public class SongInfo
	{
		public String melody;
		public int beats;
		public int subBeats;
		public int bpm;
	}

	private List<double> samples = [];

	private class SamplePlot
	{
		public List<double> samples = [];
		public Color color;
	}

	private Dictionary<string, SamplePlot> plots = [];

	private void addSamplePlot(String id, double sample, Color color)
	{
		if (!plots.TryGetValue(id, out SamplePlot value))
		{
			value = new SamplePlot
			{
				color = color
			};

			plots[id] = value;
		}

		value.samples.Add(sample);
	}
	private async Task testSfx()
	{
		var las = new LaserSfx(0.25, sampleHz, addSamplePlot);
		syntesizer = new Syntesizer();

		compressor = new Compressor();

		setupSong();

		testExplosion();
		// testEngine();
	}

	private void testExplosion()
	{
		var testInstrument = new ExplosionSfx(0.25, sampleHz);
		var instrumentId = syntesizer.addInstrument(testInstrument);
		var noteUtils = new NoteUtils();
		var randomNote = GenericUtils.RandomUtils.PickRandom(Random.Shared, noteUtils.notes);
		randomNote = "C";
		var hz = noteUtils.getFrequencyPerNote(randomNote, -2);
		var duration = 0.25;
		song.addNote(instrumentId, 0, duration, hz);
		song.commit();
	}
	private void testEngine()
	{
		var testInstrument = new EngineSfx(0.25, sampleHz, null);
		var instrumentId = syntesizer.addInstrument(testInstrument);
		var noteUtils = new NoteUtils();
		var randomNote = GenericUtils.RandomUtils.PickRandom(Random.Shared, noteUtils.notes);
		randomNote = "E";
		var hz = noteUtils.getFrequencyPerNote(randomNote, -2);
		var duration = 2;
		song.addNote(instrumentId, 0, duration, hz);
		song.commit();
	}


	private void setupSong()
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
	}


	private async Task testSong()
	{
		setupSong();

		syntesizer = new Syntesizer();
		var bell = new Bell(0.05);
		var drumKick = new DrumKick(0.25);
		var drumSnare = new DrumSnare(0.25);
		var drumHiHat = new DrumHiHat(0.25);

		var bellId = syntesizer.addInstrument(bell);
		var drumKickId = syntesizer.addInstrument(drumKick);
		var drumSnareId = syntesizer.addInstrument(drumSnare);
		var drumHiHatId = syntesizer.addInstrument(drumHiHat);

		// var sequencer = new Song.Sequencer(90, 4, 4);
		// sequencer.addChannel(drumKickId,   "X...X...X..X.X..", 60);
		// sequencer.addChannel(drumSnareId,  "..X...X...X...X.", 165);
		// sequencer.addChannel(drumHiHatId,  "X.X.X.X.X.X.X.XX", 300);
		// song.addSequencer(sequencer);

		var dbSong = new SongInfo
		{
			bpm = 62,
			beats = 3,
			subBeats = 4,
			melody = "G5-- E5-- C5-- G-- ABC5 A-C5 G----- D5-- G5-- E5-- C5-- ABC5 D5-E5 D5----E5 F5E5D5 G5-E5 D5C5---",
		};

		var mlSong = new SongInfo
		{
			bpm = 102,
			beats = 4,
			subBeats = 2,
			melody = "AGFGAAA-GGG-AC5C5-AGFGAAAAGGAGF---"
		};
		var songinfo = dbSong;

		song.addMelody(bellId, songinfo.melody, songinfo.bpm, songinfo.beats, songinfo.subBeats);
		song.commit();

		compressor = new Compressor();
	}

	private void setupAudioStreamPlayer()
	{
		player = new AudioStreamPlayer();

		AddChild(player);
		var generator = new AudioStreamGenerator();
		generator.BufferLength = 0.1f;
		player.Stream = generator;

		sampleHz = generator.MixRate;
		timestep = 1f / sampleHz;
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
		QueueRedraw();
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
			if (syntesizer.notes.Count > 0)
			{
				if (samples.Count < 20000)
				{
					samples.Add(val);
				}
			}
			frames[i] = val;
			time += timestep;
		}

		compressor.update(frames, timestep);
		Limiter.limitAudioBuffer(frames);

		var framesLR = new Vector2[framesAvailable];

		for (int i=0; i < frames.Length; i++)
		{
			framesLR[i] = Vector2.One * (float)frames[i];
		}
		playback.PushBuffer(framesLR);
	}

	private float ampMult = 500;
	private float timeScale = 1000;
	private Font font;
	public override void _Draw()
	{
		if (samples.Count == 0)
		{
			return;
		}

		var offset = Vector2.Down * 250;
		double currentTime = 0;
		foreach (var i in Enumerable.Range(0, samples.Count-1))
		{
			var x1 = i * (float)timestep * timeScale;
			var x2 = (i+1)* (float)timestep * timeScale;
			var from = new Vector2(x1, -(float)samples[i] * ampMult) + offset;
			var to = new Vector2(x2, -(float)samples[i+1]* ampMult) + offset;
			DrawLine(from, to, Colors.RebeccaPurple);
			foreach (var (id, plot) in plots)
			{
				var froms = new Vector2(x1, -(float)plot.samples[i] * ampMult) + offset;
				var tos = new Vector2(x2, -(float)plot.samples[i+1]* ampMult) + offset;
				DrawLine(froms, tos, plot.color);
			}
			currentTime += timestep * timeScale;
		}

		var points = 10;
		var interval = currentTime / points;
		foreach (var i in Enumerable.Range(0, points))
		{
			var pos = new Vector2((float)(i * interval), offset.Y + ampMult/2);
			DrawString(font, pos, $"{i * interval/timeScale:0.000}", HorizontalAlignment.Left, -1, 16);
		}
	}

}
