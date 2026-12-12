partial class Room {
	int optTurnTime;
	bool optBot;
	bool optInverted;
	bool optChecked;
	bool optQuick;
	bool optAnyBoard;

	void ParseMode() {
		optTurnTime = this.ParseGameProp("optTurnTime", 15000, 5000, 60000);
		optBot = this.ParseGameProp("optBot", false);
		optInverted = this.ParseGameProp("optInverted", false);
		optChecked = this.ParseGameProp("optChecked", false);
		optQuick = this.ParseGameProp("optQuick", false);
		optAnyBoard = this.ParseGameProp("optAnyBoard", false);
		RoomData.Clear();

		this.WriteGameProp("optTurnTime", optTurnTime);
		this.WriteGameProp("optBot", optBot);
		this.WriteGameProp("optInverted", optInverted);
		this.WriteGameProp("optChecked", optChecked);
		this.WriteGameProp("optQuick", optQuick);
		this.WriteGameProp("optAnyBoard", optAnyBoard);
		UpdateActiveCount();
	}

	void WriteWelcomeMode(ByteWriter w) {
		w.PutInt(optTurnTime);
		w.Add((byte)(
			(optBot ? (1 << 0) : 0)
			| (optInverted ? (1 << 1) : 0)
			| (optChecked ? (1 << 2) : 0)
			| (optQuick ? (1 << 3) : 0)
			| (optAnyBoard ? (1 << 4) : 0)
		));
	}
}
