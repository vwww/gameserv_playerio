partial class Room {
	int optTurnTime;
	byte optBots;
	byte optDecks;

	int MIN_PLAYERS_ACTIVE;
	int MAX_PLAYERS_ACTIVE => 16 * optDecks - 1;

	void ParseMode() {
		optTurnTime = this.ParseGameProp("optTurnTime", 20000, 5000, 60000);
		optBots = (byte)this.ParseGameProp("optBots", 2, 1, 47);
		optDecks = (byte)this.ParseGameProp("optDecks", 1, 1, 3);

		MIN_PLAYERS_ACTIVE = optBots < 2 ? 2 : 1;
		optBots = Math.Min(optBots, (byte)MAX_PLAYERS_ACTIVE);

		RoomData.Clear();

		this.WriteGameProp("optTurnTime", optTurnTime);
		this.WriteGameProp("optBots", optBots);
		this.WriteGameProp("optDecks", optDecks);
		UpdateActiveCount();
	}

	void WriteWelcomeMode(ByteWriter w) {
		w.PutInt(optTurnTime);
		w.Add((byte)(((optBots - 1) << 2) | optDecks));
	}
}
