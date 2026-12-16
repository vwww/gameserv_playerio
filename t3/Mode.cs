partial class Room {
	int optTurnTime;
	bool optBot;
	bool optInverted;
	bool optChecked;
	bool optQuick;

	void ParseMode() {
		optTurnTime = this.ParseGameProp("optTurnTime", 10000, 1500, 20000);
		optBot = this.ParseGameProp("optBot", false);
		optInverted = this.ParseGameProp("optInverted", false);
		optChecked = this.ParseGameProp("optChecked", false);
		optQuick = this.ParseGameProp("optQuick", false);

		t3AI = new TicTacToeAI(t3, optChecked, optInverted);

		RoomData.Clear();

		this.WriteGameProp("optTurnTime", optTurnTime);
		this.WriteGameProp("optBot", optBot);
		this.WriteGameProp("optInverted", optInverted);
		this.WriteGameProp("optChecked", optChecked);
		this.WriteGameProp("optQuick", optQuick);
		UpdateActiveCount();
	}

	void WriteWelcomeMode(ByteWriter w) {
		w.PutInt(optTurnTime);
		w.Add((byte)(
			(optBot ? (1 << 0) : 0)
			| (optInverted ? (1 << 1) : 0)
			| (optChecked ? (1 << 2) : 0)
			| (optQuick ? (1 << 3) : 0)
		));
	}
}
