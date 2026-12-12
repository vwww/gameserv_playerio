partial class Room {
	byte optBots;
	bool optIndependent;
	int optTeams;

	int MIN_PLAYERS_ACTIVE;

	void ParseMode() {
		optBots = (byte)this.ParseGameProp("optBots", 8, 0, 125);
		optIndependent = this.ParseGameProp("optIndependent", false);
		optTeams = this.ParseGameProp("optTeams", 0, 0, 45);

		MIN_PLAYERS_ACTIVE = optTeams == 0 ? optIndependent ? 1 : 2 : optTeams;
		// MIN_PLAYERS_ACTIVE = optBots < MIN_PLAYERS_ACTIVE ? MIN_PLAYERS_ACTIVE : 1;

		RoomData.Clear();

		this.WriteGameProp("optBots", optBots);
		this.WriteGameProp("optIndependent", optIndependent);
		this.WriteGameProp("optTeams", optTeams);
		UpdateActiveCount();
	}

	void WriteWelcomeMode(ByteWriter w) {
		w.Add(optBots);
		w.Add((byte)((optIndependent ? 1 : 0) | (optTeams << 1)));
	}
}
