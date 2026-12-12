partial class Room {
	int optTurnTime;
	byte optBots;
	ushort optScoreTarget;

	bool optSkipEmpty;
	bool optSkipPass;
	bool optSkipOnlyMove;
	bool optPre;
	bool optPost;

	int MIN_PLAYERS_ACTIVE = 2;
	const int MAX_PLAYERS_ACTIVE = 4;

	void ParseMode() {
		optTurnTime = this.ParseGameProp("optTurnTime", 30000, 5000, 120000);
		optBots = (byte)this.ParseGameProp("optBots", 2, 1, 4);
		optScoreTarget = (ushort)this.ParseGameProp("optScoreTarget", 121, 1, 10000);
		optSkipEmpty = this.ParseGameProp("optSkipEmpty", true);
		optSkipPass = this.ParseGameProp("optSkipPass", true);
		optSkipOnlyMove = this.ParseGameProp("optSkipOnlyMove", false);
		optPre = this.ParseGameProp("optPre", false);
		optPost = this.ParseGameProp("optPost", true);

		MIN_PLAYERS_ACTIVE = optBots < 2 ? 2 : 1;

		RoomData.Clear();

		this.WriteGameProp("optTurnTime", optTurnTime);
		this.WriteGameProp("optBots", optBots);
		this.WriteGameProp("optScoreTarget", optScoreTarget);
		this.WriteGameProp("optSkipEmpty", optSkipEmpty);
		this.WriteGameProp("optSkipPass", optSkipPass);
		this.WriteGameProp("optSkipOnlyMove", optSkipOnlyMove);
		this.WriteGameProp("optPre", optPre);
		this.WriteGameProp("optPost", optPost);
		UpdateActiveCount();
	}

	void WriteWelcomeMode(ByteWriter w) {
		w.PutULong((ulong)optTurnTime);
		w.Add((byte)(((optBots - 1) << 5)
			| (optSkipEmpty ? (1 << 0) : 0)
			| (optSkipPass ? (1 << 1) : 0)
			| (optSkipOnlyMove ? (1 << 2) : 0)
			| (optPre ? (1 << 3) : 0)
			| (optPost ? (1 << 4) : 0)));
		w.PutULong(optScoreTarget - 1u);
	}
}
