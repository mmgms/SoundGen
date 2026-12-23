using Godot;
using System;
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
		setupAudioStreamPlayer();
		_ = testSong();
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
	private async Task testSfx()
	{
		var testInstrument = new TestFilter(0.5, sampleHz);
		syntesizer = new Syntesizer();
		var instrumentId = syntesizer.addInstrument(testInstrument);

		compressor = new Compressor();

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

		song.addNote(instrumentId, 0, 1, 0);
		song.commit();
	}

	private async Task testSong()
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
		var bell = new Harmonica(0.05);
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
		var songinfo = mlSong;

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
		Limiter.limitAudio(frames);

		var framesLR = new Vector2[framesAvailable];

		for (int i=0; i < frames.Length; i++)
		{
			framesLR[i] = Vector2.One * (float)frames[i];
		}
		playback.PushBuffer(framesLR);
	}
}
