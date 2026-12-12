partial class Room {
	byte optBots;
	bool optInverted;
	bool optAddRandom;
	int optTeams;

	int MIN_PLAYERS_ACTIVE;

	void ParseMode() {
		optBots = (byte)this.ParseGameProp("optBots", 8, 0, 125);
		optInverted = this.ParseGameProp("optInverted", false);
		optAddRandom = this.ParseGameProp("optAddRandom", false);
		optTeams = this.ParseGameProp("optTeams", 0, 0, 45);

		MIN_PLAYERS_ACTIVE = optTeams == 0 ? 2 : optTeams;
		// MIN_PLAYERS_ACTIVE = optBots < MIN_PLAYERS_ACTIVE ? MIN_PLAYERS_ACTIVE : 1;

		RoomData.Clear();

		this.WriteGameProp("optBots", optBots);
		this.WriteGameProp("optInverted", optInverted);
		this.WriteGameProp("optAddRandom", optAddRandom);
		this.WriteGameProp("optTeams", optTeams);
		UpdateActiveCount();
	}

	void WriteWelcomeMode(ByteWriter w) {
		w.Add(optBots);
		w.Add((byte)(
			(optInverted ? (1 << 0) : 0)
			| (optAddRandom ? (1 << 1) : 0)
			| (optTeams << 2)
		));
	}
}
