using System.Collections.Generic;
using System.Linq;

namespace Synth;

public interface IInstrument
{
	public (double, bool) sound(double time, Note note);
}
public class Note
{
	public double timeStampOn;
	public double timeStampOff;
	public int instrumentId;
	public double hz;
	public bool active;

}

public class Syntesizer
{
	Dictionary<int, Note> notes = [];
	Dictionary<int, IInstrument> instruments = [];

	int currInstrId = 0;
	int currNoteId = 0;

	public int addInstrument(IInstrument instrument)
	{
		var id = currInstrId;
		instruments[id] = instrument;
		currInstrId += 1;
		return id;
	}

	public double sound(double time)
	{
		double mixedOut = 0;

		foreach (var (id, note) in notes)
		{
			var (sound, noteFinished) = instruments[note.instrumentId].sound(time, note);

			mixedOut += sound;
			if (noteFinished)
			{
				note.active = false;
			}
		}

		var idToRemove = notes.Where((x) => x.Value.active = false).Select((x) => x.Key).ToList();
		idToRemove.ForEach((x) => notes.Remove(x));

		return mixedOut;
	}

	public void playNote(int id, double hz, double time, int instrumentId)
	{
		notes[id] = new Note
		{
			hz = hz,
			instrumentId = instrumentId,
			timeStampOn = time,
			active = true
		};
	}
	
	public void stopNote(int id, double time)
	{
		notes[id].timeStampOff = time;
	}

}