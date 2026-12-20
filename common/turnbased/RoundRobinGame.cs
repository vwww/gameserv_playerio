partial class RoundPlayerInfo {
	public int owner;
}

partial class RoundDiscInfo {
	public string ownerName;
	public int ownerNum;
}

partial class Room {
	readonly List<RoundPlayerInfo> playerInfo = new();
	readonly List<RoundDiscInfo> discInfo = new();
	int turnIndex;
	int discIndex;

	readonly RNG rng = new();

	partial void WriteWelcome2(ByteWriter b) {
		WriteWelcomeRoundPlayers(b);
		WriteWelcome3(b);
	}
	partial void WriteWelcome3(ByteWriter b);

	partial void WriteRoundStartInfo2(ByteWriter b) {
		SetTurnOrder();

		WriteRoundStartPlayers(b);
		WriteRoundStartInfo3(b);
	}
	partial void WriteRoundStartInfo3(ByteWriter b);

	static int RemapBotPN(int pn) => pn < 0 ? pn - 1 : pn;

	void FillBots() {
		for (var i = roundCurPlayers.Count; i < optBots; i++) {
			playerInfo.Add(new RoundPlayerInfo { owner = -1 });
		}
	}

	void NumberBots() {
		int botNum = -1;
		foreach (var p in playerInfo) {
			if (p.owner < 0) {
				p.owner = botNum--;
			}
		}
	}

	void WriteWelcomeRoundPlayers(ByteWriter b) {
		// Write player infos
		foreach (var p in playerInfo) {
			b.PutInt(RemapBotPN(p.owner));
			WritePlayerInfo(b, p);
		}
		b.PutInt(-1);
		if (playerInfo.Count > 0) {
			b.PutInt(turnIndex);
		}

		// Write disc infos
		foreach (var d in discInfo) {
			b.PutInt(RemapBotPN(d.ownerNum));
			if (d.ownerNum >= 0) {
				b.PutString(d.ownerName);
			}
			WriteDiscInfo(b, d);
		}
		b.PutInt(-1);
		if (discInfo.Count > 0) {
			b.PutInt(discIndex);
		}
	}

	void WriteRoundStartPlayers(ByteWriter b) {
		foreach (var p in playerInfo) {
			b.PutInt(RemapBotPN(p.owner));
		}
		b.PutInt(-1);
	}

	void InitPlayers() {
		playerInfo.AddRange(
			roundCurPlayers.Select(c => new RoundPlayerInfo { owner = c.cn })
		);
		turnIndex = 0;
		discIndex = 0;
	}

	void CheckLeavingPlayer(Player player) {
		var i = playerInfo.FindIndex((p) => p.owner == player.cn);
		if (i != -1) {
			if (EliminatePlayer(i, out bool moveStart, true)) {
				turnTimer?.Stop();
				turnTimer = null;

				CheckWin(moveStart);
			}
		}
	}

	void GameOverCleanup() {
		playerInfo.Clear();
		discInfo.Clear();
	}

	void RotatePlayers() {
		if (++turnIndex == playerInfo.Count) {
			turnIndex = 0;
		}
	}

	bool EliminatePlayer(int pn, out bool moveStarted, bool early = false) {
		var p = playerInfo[pn];
		var d = new RoundDiscInfo();
		var c = p.owner >= 0 ? players[p.owner] : null;

		d.ownerName = c?.name;
		d.ownerNum = p.owner;

		var b = new ByteWriter();
		b.PutType(early ? MsgS2C.PLAYER_ELIMINATE_EARLY : MsgS2C.PLAYER_ELIMINATE);
		b.PutInt(pn);
		bool insertTop = WriteEliminateInfo(b, d, pn, p, c, early, out bool newMove, out moveStarted);
		Broadcast(b.ToArray());

		playerInfo.RemoveAt(pn);
		discInfo.Insert(discIndex, d);

		if (insertTop) {
			discIndex++;
		}

		return newMove;
	}
}
