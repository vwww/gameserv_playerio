partial class Room {
	int optTurnTime;
	byte optBots; // 4 = no bots

	bool optSpecialSkip;
	bool optTrackerPersist;
	bool optReveal;
	bool optChaosPower;
	bool optSelfInvestigate;
	bool optSelfExecute;
	ModeTie optTie;
	byte optHitlerKnow;
	ushort optLiberalDeck;
	ushort optFascistDeck;
	byte optLiberalStart;
	byte optFascistStart;
	byte optVetoUnlock;
	byte optHitlerElection;
	byte optRelaxTermLimits;

	int MIN_PLAYERS_ACTIVE;
	const int MAX_PLAYERS_ACTIVE = 10;

	void ParseMode() {
		optTurnTime = this.ParseGameProp("optTurnTime", 30000, 5000, 300000);
		optBots = (byte)this.ParseGameProp("optBots", 5, 4, 10);
		optSpecialSkip = this.ParseGameProp("optSpecialSkip", false);
		optTrackerPersist = this.ParseGameProp("optTrackerPersist", false);
		optReveal = this.ParseGameProp("optReveal", false);
		optChaosPower = this.ParseGameProp("optChaosPower", false);
		optSelfInvestigate = this.ParseGameProp("optSelfInvestigate", true);
		optSelfExecute = this.ParseGameProp("optSelfExecute", true);
		optTie = (ModeTie)this.ParseGameProp("optTie", (int)ModeTie.NEIN, 0, (int)ModeTie.NUM - 1);
		optHitlerKnow = (byte)this.ParseGameProp("optHitlerKnow", 6, 4, 10);
		optLiberalDeck = (ushort)this.ParseGameProp("optLiberalDeck", 6, 1, 256);
		optFascistDeck = (ushort)this.ParseGameProp("optFascistDeck", 11, 1, 256);
		optLiberalStart = (byte)this.ParseGameProp("optLiberalStart", 0, 0, 4);
		optFascistStart = (byte)this.ParseGameProp("optFascistStart", 0, 0, 5);
		optVetoUnlock = (byte)this.ParseGameProp("optVetoUnlock", 5, 0, 6);
		optHitlerElection = (byte)this.ParseGameProp("optHitlerElection", 3, 0, 6);
		optRelaxTermLimits = (byte)this.ParseGameProp("optRelaxTermLimits", 5, 2, 10);

		MIN_PLAYERS_ACTIVE = optBots < 5 ? 5 : 1;

		optLiberalDeck = Math.Max(optLiberalDeck, (ushort)(5 - optLiberalStart));
		optFascistDeck = Math.Max(optFascistDeck, (ushort)Math.Max(6 - optFascistStart, 12 - optLiberalStart - optFascistStart - optLiberalDeck));

		RoomData.Clear();

		this.WriteGameProp("optTurnTime", optTurnTime);
		this.WriteGameProp("optBots", optBots);
		this.WriteGameProp("optSpecialSkip", optSpecialSkip);
		this.WriteGameProp("optTrackerPersist", optTrackerPersist);
		this.WriteGameProp("optReveal", optReveal);
		this.WriteGameProp("optChaosPower", optChaosPower);
		this.WriteGameProp("optSelfInvestigate", optSelfInvestigate);
		this.WriteGameProp("optSelfExecute", optSelfExecute);
		this.WriteGameProp("optTie", (int)optTie);
		this.WriteGameProp("optHitlerKnow", optHitlerKnow);
		this.WriteGameProp("optLiberalDeck", optLiberalDeck);
		this.WriteGameProp("optFascistDeck", optFascistDeck);
		this.WriteGameProp("optLiberalStart", optLiberalStart);
		this.WriteGameProp("optFascistStart", optFascistStart);
		this.WriteGameProp("optVetoUnlock", optVetoUnlock);
		this.WriteGameProp("optHitlerElection", optHitlerElection);
		this.WriteGameProp("optRelaxTermLimits", optRelaxTermLimits);
		UpdateActiveCount();
	}

	void WriteWelcomeMode(ByteWriter w) {
		w.PutULong((ulong)optTurnTime);
		w.Add((byte)(
			(optBots - 4)
			| ((int)optTie << 3)
		));
		w.Add((byte)(
			(optHitlerKnow - 4)
			| (optVetoUnlock << 3)
		));
		w.Add((byte)(
			optLiberalStart
			| (optFascistStart << 3)
		));
		w.Add((byte)(
			optHitlerElection
			| (optRelaxTermLimits << 3)
		));
		w.Add((byte)(optLiberalDeck - 1));
		w.Add((byte)(optFascistDeck - 1));
		w.Add((byte)(
			(optSpecialSkip ? (1 << 0) : 0)
			| (optTrackerPersist ? (1 << 1) : 0)
			| (optReveal ? (1 << 2) : 0)
			| (optChaosPower ? (1 << 3) : 0)
			| (optSelfInvestigate ? (1 << 4) : 0)
			| (optSelfExecute ? (1 << 5) : 0)
		));
	}
}

enum ModeTie {
	NEIN,
	JA,
	PRESIDENT,
	CHANCELLOR,
	RANDOM,
	NUM,
}
