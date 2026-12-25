partial class RoundPlayerInfo {
	public SecretRole role;
	public bool investigated;
	public bool executed;
	public bool voteReady;
	public bool voteJa;
}

partial class RoundDiscInfo {
	public SecretRole role;
	public ulong duration;
}

partial class Room {
	int ROUND_TIME => optTurnTime;

	readonly SecretRole[] ROLES = new[] {
		SecretRole.HITLER, SecretRole.FASCIST, SecretRole.LIBERAL, SecretRole.LIBERAL, SecretRole.LIBERAL,
		SecretRole.LIBERAL, SecretRole.FASCIST, SecretRole.LIBERAL, SecretRole.FASCIST, SecretRole.LIBERAL,
	};
	Policy[] deck;
	int deckIndex;

	GamePhase phase;
	int turnNum;
	int chancellorIndex;
	int initialPlayerCount;
	int playersAlive;
	int enactedLiberal;
	int enactedFascist;
	int electionTracker;
	int specialReturnIndex;
	int lastPresidentIndex;
	int lastChancellorIndex;
	bool liberalWin;
	DateTime startTime;

	int pendingMove;
	bool pendingFlag;

	void SetTurnOrder() {
		FillBots();
		rng.Shuffle(playerInfo);
		NumberBots();
	}

	void WritePlayerInfo(ByteWriter b, RoundPlayerInfo p) {
		b.Add((byte)(
			(p.investigated ? (1 << 2) : 0)
			| (p.executed ? (1 << 3) : 0)
			| (phase == GamePhase.ELECT && p.voteReady ? (1 << 4) : 0)
			| (optReveal && p.executed ? (int)p.role : 0)));
	}

	void WriteDiscInfo(ByteWriter b, RoundDiscInfo d) {
		b.PutULong((d.duration << 2) | (optReveal ? (ulong)d.role : 0));
	}

	partial void WriteRoundStartInfo3(ByteWriter b) {
		phase = GamePhase.NOMINATE;
		turnNum = 0;
		chancellorIndex = -1;
		enactedLiberal = optLiberalStart;
		enactedFascist = optFascistStart;
		electionTracker = 0;
		specialReturnIndex = -1;
		lastPresidentIndex = -1;
		lastChancellorIndex = -1;
		initialPlayerCount = playersAlive = playerInfo.Count;
		liberalWin = false;
		startTime = DateTime.UtcNow;
		deck = new Policy[optLiberalDeck + optFascistDeck];
		deckIndex = 0;

		for (var i = 0; i < optFascistDeck; i++) {
			deck[i] = Policy.FASCIST;
		}
		rng.Shuffle(deck);

		// Assign roles
		var roles = ROLES.Take(playerInfo.Count).ToArray();
		rng.Shuffle(roles);
		for (var i = 0; i < playerInfo.Count; i++) playerInfo[i].role = roles[i];

		// Send role information to players
		var msgLiberal = new ByteWriter()
			.PutType(MsgS2C.PLAYER_PRIVATE_INFO_ROLE)
			.PutInt(0)
			.ToArray();
		var msgFascist = new ByteWriter()
			.PutType(MsgS2C.PLAYER_PRIVATE_INFO_ROLE)
			.PutInt(1);
		for (var i = 0; i < playerInfo.Count; i++) {
			if (playerInfo[i].role == SecretRole.HITLER) {
				msgFascist.PutInt(i);
			}
		}
		for (var i = 0; i < playerInfo.Count; i++) {
			if (playerInfo[i].role == SecretRole.FASCIST) {
				msgFascist.PutInt(i);
			}
		}
		var msgHitler = msgFascist;

		if (initialPlayerCount > optHitlerKnow) {
			msgHitler = new ByteWriter()
				.PutType(MsgS2C.PLAYER_PRIVATE_INFO_ROLE)
				.PutInt(2);
		}

		var msgByRole = new[] { msgLiberal, msgFascist, msgHitler };

		// defer to avoid sending PLAYER_PRIVATE_INFO_ROLE before ROUND_START
		ScheduleCallback(() => {
			lock (players) {
				if (state != GameState.ACTIVE) return;

				foreach (var p in playerInfo) {
					if (p.owner >= 0) {
						players[p.owner].Send(msgByRole[(int)p.role]);
					}
				}

				InitializeTarget(CanNominate);
			}
		}, 25);
	}

	partial void WriteWelcome3(ByteWriter b) {
		if (state != GameState.ACTIVE) return;

		b.Add((byte)(
			((int)phase << 5)
			| turnNum
			));
		b.Add((byte)(
			(enactedLiberal << 5)
			| (enactedFascist << 2)
			| electionTracker
			));
		b.PutInt(chancellorIndex);
		b.PutInt(specialReturnIndex);
		b.PutInt(lastPresidentIndex);
		b.PutInt(lastChancellorIndex);
		b.Add((byte)deckIndex);
	}

	void MoveStarted() {
		if (phase != GamePhase.ELECT && GetActorCN() < 0) {
			MakeBotMove();

			var botDelay = rng.Next(1000, 2000);
			ScheduleCallback(() => {
				lock (players) {
					if (state == GameState.ACTIVE) {
						TurnEnd();
					}
				}
			}, botDelay);
		}
	}

	bool CanMakeMove(Player player) => phase != GamePhase.ELECT && GetActorCN() == player.cn;

	bool IsGameOver() => phase >= GamePhase.END;

	void GameOver() {
		if (phase != GamePhase.END_EARLY) {
			foreach (var p in playerInfo) {
				if (p.owner < 0) continue;
				var player = players[p.owner];
				if (p.role == SecretRole.LIBERAL == liberalWin) {
					player.score.AddWin();
				} else {
					player.score.AddLoss();
				}
			}
		}

		byte deckPolicies = 0;
		for (int i = deckIndex, j = 0; i < deck.Length && j < 8; i++, j++) {
			if (deck[i] != Policy.LIBERAL) {
				deckPolicies |= (byte)(1u << j);
			}
		}

		byte discardPolicies = 0;
		var enacted = enactedLiberal + enactedFascist - optLiberalStart - optFascistStart;
		for (int i = deckIndex - 1, j = 0; i >= enacted && j < 8; i--, j++) {
			if (deck[i] != Policy.LIBERAL) {
				discardPolicies |= (byte)(1u << j);
			}
		}

		var duration = (ulong)(DateTime.UtcNow - startTime).TotalMilliseconds;

		var b = new ByteWriter()
			.PutType(MsgS2C.END_ROUND)
			.PutULong((duration << 2) | (phase == GamePhase.END_EARLY ? 0u : liberalWin ? 1u : 2u));
		b.Add(deckPolicies);
		b.Add(discardPolicies);
		foreach (var p in playerInfo) {
			b.Add((byte)p.role);
		}
		foreach (var d in discInfo) {
			b.Add((byte)d.role);
		}
		Broadcast(b.ToArray());
	}

	bool WriteEliminateInfo(ByteWriter b, RoundDiscInfo d, int pn, RoundPlayerInfo p, Player c, bool early, out bool newMove, out bool moveStarted) {
		d.role = p.role;
		b.PutULong(d.duration = (ulong)(DateTime.UtcNow - startTime).TotalMilliseconds);

		var noPenalty = playerInfo.All((pl) => pl.owner < 0 || pl == p);
		if (newMove = noPenalty || !p.executed) {
			if (!p.executed) {
				playersAlive--;
			}
			phase = GamePhase.END_EARLY;
		} else if (!noPenalty) {
			c.score.AddLoss();
		}
		moveStarted = false;

		var nextPlayerNum = NextAlive(pn);
		if (nextPlayerNum > pn) nextPlayerNum--;
		FixPlayerIndex(ref turnIndex, pn, nextPlayerNum);
		FixPlayerIndex(ref chancellorIndex, pn, -1);
		FixPlayerIndex(ref specialReturnIndex, pn, nextPlayerNum);
		FixPlayerIndex(ref lastPresidentIndex, pn, -1);
		FixPlayerIndex(ref lastChancellorIndex, pn, -1);

		return false;
	}

	static void FixPlayerIndex(ref int i, int removed, int replacement) {
		if (i > removed) i--;
		else if (i == removed) i = replacement;
	}

	void InitializeTarget(Func<int, bool> predicate) {
		PlayerIfHuman(playerInfo[turnIndex].owner)?.Send(new ByteWriter()
			.PutType(MsgS2C.MOVE_CONFIRM)
			.PutInt(pendingMove = PickTarget(predicate))
			.ToArray());
	}

	void ProcessMsgMoveSet(Player player, ByteReader msg) {
		var move = msg.GetInt();

		if (state != GameState.ACTIVE
			|| GetActorCN() != player.cn
			|| phase != GamePhase.NOMINATE
				&& phase != GamePhase.LEGISLATIVE_DISCARD
				&& phase != GamePhase.LEGISLATIVE_ENACT
				&& phase != GamePhase.EXECUTIVE_INVESTIGATE
				&& phase != GamePhase.EXECUTIVE_SPECIAL
				&& phase != GamePhase.EXECUTIVE_EXECUTE) return;

		player.Send(new ByteWriter()
			.PutType(MsgS2C.MOVE_CONFIRM)
			.PutInt(pendingMove = move)
			.ToArray());
	}

	void ProcessMsgMoveFlag(Player player, ByteReader msg, bool flag) {
		if (state != GameState.ACTIVE) return;

		if (phase == GamePhase.ELECT) {
			var voter = playerInfo.Find(p => p.owner == player.cn);
			if (voter == null || voter.executed) return;
			voter.voteJa = flag;
		} else {
			if (phase != GamePhase.LEGISLATIVE_ENACT && phase != GamePhase.LEGISLATIVE_VETO || GetActorCN() != player.cn) {
				return;
			}

			pendingFlag = flag;
		}

		player.Send(new ByteWriter()
			.PutType(flag ? MsgS2C.MOVE_CONFIRM_FLAG1 : MsgS2C.MOVE_CONFIRM_FLAG0)
			.ToArray());
	}

	void ProcessMsgMoveReady(Player player) {
		if (state != GameState.ACTIVE || phase != GamePhase.ELECT) return;

		var pn = playerInfo.FindIndex(p => p.owner == player.cn);
		if (pn == -1) {
			return;
		}

		var p = playerInfo[pn];
		if (p == null || p.executed || p.voteReady) return;

		p.voteReady = true;
		if (playerInfo.All(p => p.executed || p.voteReady)) {
			TurnEnd();
		} else {
			Broadcast(new ByteWriter()
				.PutType(MsgS2C.MOVE_READY)
				.PutInt(pn));
		}
	}

	int GetActorCN() => playerInfo[phase == GamePhase.LEGISLATIVE_ENACT ? chancellorIndex : turnIndex].owner;

	void MakeBotMove() {
		switch (phase) {
			case GamePhase.NOMINATE:
				pendingMove = PickTarget(CanNominate);
				break;
			case GamePhase.LEGISLATIVE_DISCARD:
				pendingMove = rng.Next(3);
				break;
			case GamePhase.LEGISLATIVE_ENACT:
				pendingMove = rng.Next(2);
				pendingFlag = enactedFascist >= optVetoUnlock && rng.NextBool();
				break;
			case GamePhase.LEGISLATIVE_VETO:
				pendingFlag = rng.NextBool();
				break;
			case GamePhase.EXECUTIVE_INVESTIGATE:
				pendingMove = PickTarget(CanInvestigate);
				break;
			case GamePhase.EXECUTIVE_SPECIAL:
				pendingMove = PickTarget(CanSpecialElect);
				break;
			case GamePhase.EXECUTIVE_EXECUTE:
				pendingMove = PickTarget(CanExecute);
				break;
		}
	}

	void MoveEnded() {
		var msg = new ByteWriter()
			.PutType(MsgS2C.END_TURN);

		switch (phase) {
			case GamePhase.NOMINATE:
				ResolveNominate(pendingMove, msg);
				break;
			case GamePhase.ELECT:
				ResolveElection(msg);
				break;
			case GamePhase.LEGISLATIVE_DISCARD:
				ResolvePresidentDiscard(pendingMove);
				break;
			case GamePhase.LEGISLATIVE_ENACT:
				ResolveChancellorEnact(pendingMove, pendingFlag, msg);
				break;
			case GamePhase.LEGISLATIVE_VETO:
				ResolveVeto(pendingFlag, msg);
				break;
			case GamePhase.EXECUTIVE_INVESTIGATE:
				Investigate(pendingMove, msg);
				break;
			case GamePhase.EXECUTIVE_SPECIAL:
				CallSpecialElection(pendingMove, msg);
				break;
			case GamePhase.EXECUTIVE_EXECUTE:
				ExecutePlayer(pendingMove, msg);
				break;
		}

		Broadcast(msg.ToArray());

		if (phase == GamePhase.ELECT && playerInfo.All(p => p.executed || p.voteReady)) {
			MoveEnded();
		}
	}

	void ResolveNominate(int target, ByteWriter msg) {
		if (!CanTarget(target) || !CanNominate(target)) {
			target = PickTarget(CanNominate);
		}
		msg.PutInt(target);

		chancellorIndex = target;

		// Start Election
		phase = GamePhase.ELECT;
		foreach (var p in playerInfo) {
			if (p.executed) continue;
			p.voteReady = p.owner < 0;
			p.voteJa = rng.NextBool();

			PlayerIfHuman(p.owner)?.Send(new ByteWriter()
				.PutType(p.voteJa ? MsgS2C.MOVE_CONFIRM_FLAG1 : MsgS2C.MOVE_CONFIRM_FLAG0)
				.ToArray());
		}
	}

	void ResolveElection(ByteWriter msg) {
		var yes = playerInfo.Count(p => !p.executed && p.voteJa);
		var no = playersAlive - yes;

		bool passed = yes > no;
		if (yes == no) {
			passed = optTie switch {
				ModeTie.PRESIDENT => playerInfo[turnIndex].voteJa,
				ModeTie.CHANCELLOR => playerInfo[chancellorIndex].voteJa,
				ModeTie.RANDOM => rng.NextBool(),
				_ => optTie == ModeTie.JA,
			};
		}

		bool hitlerWin = passed
			&& enactedFascist >= optHitlerElection
			&& playerInfo[chancellorIndex].role == SecretRole.HITLER;

		msg.Add((byte)((Math.Min(yes, no) << 2) | (passed ? hitlerWin ? 2 : 1 : 0)));

		for (var i = 0; i < playerInfo.Count; i++) {
			if (!playerInfo[i].executed && playerInfo[i].voteJa == !passed) {
				msg.PutInt(i);
			}
		}

		if (!passed) {
			FailGovernment(msg);
			return;
		}

		lastPresidentIndex = turnIndex;
		lastChancellorIndex = chancellorIndex;

		if (hitlerWin) {
			liberalWin = false;
			phase = GamePhase.END;
			return;
		}

		// Start Legislative Session
		phase = GamePhase.LEGISLATIVE_DISCARD;
		pendingMove = rng.Next(3);

		PlayerIfHuman(playerInfo[turnIndex].owner)?.Send(new ByteWriter()
			.PutType(MsgS2C.PLAYER_PRIVATE_INFO_POLICY_PRESIDENT)
			.PutInt(
				((int)deck[deckIndex] << 0)
				| ((int)deck[deckIndex + 1] << 1)
				| ((int)deck[deckIndex + 2] << 2))
			.PutType(MsgS2C.MOVE_CONFIRM)
				.PutInt(pendingMove)
			.ToArray());
	}

	void ResolvePresidentDiscard(int choice) {
		if (choice < 0 || choice > 2) {
			choice = rng.Next(3);
		}
		Util.Swap(deck, deckIndex, deckIndex + choice);
		deckIndex++;

		phase = GamePhase.LEGISLATIVE_ENACT;
		pendingMove = rng.Next(2);
		pendingFlag = rng.NextBool();

		PlayerIfHuman(playerInfo[chancellorIndex].owner)?.Send(new ByteWriter()
			.PutType(MsgS2C.PLAYER_PRIVATE_INFO_POLICY_CHANCELLOR)
			.PutInt(
				((int)deck[deckIndex] << 0)
				| ((int)deck[deckIndex + 1] << 1))
			.PutType(MsgS2C.MOVE_CONFIRM)
				.PutInt(pendingMove)
			.PutType(pendingFlag ? MsgS2C.MOVE_CONFIRM_FLAG1 : MsgS2C.MOVE_CONFIRM_FLAG0)
			.ToArray());
	}

	void ResolveChancellorEnact(int choice, bool requestVeto, ByteWriter msg) {
		if (choice < 0 || choice > 1) {
			choice = rng.Next(2);
		}
		if (choice == 0) {
			Util.Swap(deck, deckIndex, deckIndex + 1);
		}
		deckIndex++;

		if (enactedFascist >= optVetoUnlock) {
			var vetoRequested = requestVeto;
			msg.Add((byte)(vetoRequested ? 1 : 0));

			if (vetoRequested) {
				phase = GamePhase.LEGISLATIVE_VETO;
				pendingFlag = rng.NextBool();

				PlayerIfHuman(playerInfo[turnIndex].owner)?.Send(new ByteWriter()
					.PutType(pendingFlag ? MsgS2C.MOVE_CONFIRM_FLAG1 : MsgS2C.MOVE_CONFIRM_FLAG0)
					.ToArray());
				return;
			}
		}

		EnactPolicy(msg);
	}

	void ResolveVeto(bool allow, ByteWriter msg) {
		msg.PutInt(allow ? 1 : 0);
		if (allow) {
			ConsumeDeck(enactedLiberal + enactedFascist - optLiberalStart - optFascistStart);
			FailGovernment(msg);
		} else {
			EnactPolicy(msg);
		}
	}

	void ConsumeDeck(int enacted) {
		if (deck.Length - ++deckIndex < 3) {
			rng.Shuffle(deck, enacted);
			deckIndex = enacted;
		}
	}

	void FailGovernment(ByteWriter msg) {
		if (++electionTracker == 3) {
			lastPresidentIndex = -1;
			lastChancellorIndex = -1;
			EnactPolicy(msg);
		} else {
			EndGovernment();
		}
	}

	void EnactPolicy(ByteWriter msg) {
		var policy = deck[deckIndex];

		var enacted = enactedLiberal + enactedFascist - optLiberalStart - optFascistStart;
		Util.Swap(deck, enacted, deckIndex);
		enacted++;

		ConsumeDeck(enacted);

		msg.Add((byte)policy);

		var trackerReachedThree = electionTracker == 3;
		if (!optTrackerPersist || trackerReachedThree) {
			electionTracker = 0;
		}

		if (policy == Policy.LIBERAL) {
			// Enact Liberal policy
			if (++enactedLiberal >= 5) {
				liberalWin = true;
				phase = GamePhase.END;
				return;
			}
		} else {
			// Enact Fascist policy
			if (++enactedFascist >= 6) {
				liberalWin = false;
				phase = GamePhase.END;
				return;
			}
		}

		if (policy == Policy.FASCIST && (optChaosPower || !trackerReachedThree) && ApplyPower()) {
			return;
		}
		EndGovernment();
	}

	bool ApplyPower() {
		Func<int, bool> predicate;

		switch (enactedFascist) {
			case 1:
				if (initialPlayerCount <= 8) {
					return false;
				}
				phase = GamePhase.EXECUTIVE_INVESTIGATE;
				predicate = CanInvestigate;
				break;
			case 2:
				if (initialPlayerCount <= 6) {
					return false;
				}
				phase = GamePhase.EXECUTIVE_INVESTIGATE;
				predicate = CanInvestigate;
				break;
			case 3:
				if (initialPlayerCount <= 6) {
					SendPolicyPeek();
					return false;
				}
				phase = GamePhase.EXECUTIVE_SPECIAL;
				predicate = CanSpecialElect;
				break;
			default:
				phase = GamePhase.EXECUTIVE_EXECUTE;
				predicate = CanExecute;
				break;
		}

		ScheduleCallback(() => {
			lock (players) {
				if (state != GameState.ACTIVE) return;

				InitializeTarget(CanNominate);
			}
		}, 25);

		return true;
	}

	void SendPolicyPeek() {
		PlayerIfHuman(playerInfo[turnIndex].owner)?.Send(new ByteWriter()
			.PutType(MsgS2C.PLAYER_PRIVATE_INFO_POLICY_PEEK)
			.PutInt(
				((int)deck[deckIndex] << 0)
				| ((int)deck[deckIndex + 1] << 1)
				| ((int)deck[deckIndex + 2] << 2))
			.ToArray());
	}

	bool CanTarget(int target) => target >= 0 && target < playerInfo.Count;

	bool CanNominate(int target) => target != turnIndex
		&& target != lastChancellorIndex
		&& !playerInfo[target].executed
		&& (playersAlive <= optRelaxTermLimits || target != lastPresidentIndex);

	bool CanInvestigate(int target) => !playerInfo[target].executed
			&& !playerInfo[target].investigated
			&& (optSelfInvestigate || target != turnIndex);

	bool CanExecute(int target) => !playerInfo[target].executed && (optSelfExecute || target != turnIndex);

	bool CanSpecialElect(int target) => !playerInfo[target].executed && target != turnIndex;

	int PickTarget(Func<int, bool> predicate) {
		var candidates = Enumerable.Range(0, playerInfo.Count).Where(predicate).ToList();
		return rng.Choice(candidates);
	}

	void CallSpecialElection(int target, ByteWriter msg) {
		if (!CanTarget(target) || !CanSpecialElect(target)) {
			target = PickTarget(CanSpecialElect);
		}
		msg.PutInt(target);

		EndGovernment(target);
	}

	void Investigate(int target, ByteWriter msg) {
		if (!CanTarget(target) || !CanInvestigate(target)) {
			target = PickTarget(CanInvestigate);
		}
		msg.PutInt(target);

		var targetPlayer = playerInfo[target];
		targetPlayer.investigated = true;

		PlayerIfHuman(playerInfo[turnIndex].owner)?.Send(new ByteWriter()
			.PutType(MsgS2C.PLAYER_PRIVATE_INFO_INVESTIGATION)
			.PutInt((target << 1) | (targetPlayer.role != SecretRole.LIBERAL ? 1 : 0))
			.ToArray());
		EndGovernment();
	}

	void ExecutePlayer(int target, ByteWriter msg) {
		if (!CanTarget(target) || !CanExecute(target)) {
			target = PickTarget(CanExecute);
		}

		var p = playerInfo[target];
		var wasHitler = p.role == SecretRole.HITLER;
		msg.Add((byte)((target << 2) | (optReveal || wasHitler ? (int)p.role : 0)));

		p.executed = true;
		playersAlive--;
		if (target == specialReturnIndex) {
			specialReturnIndex = NextAlive(target);
		}
		if (wasHitler) {
			liberalWin = true;
			phase = GamePhase.END;
		} else {
			EndGovernment();
		}
	}

	void EndGovernment(int target = -1) {
		if (target != -1) {
			// Start Special Election
			if (!optSpecialSkip) {
				specialReturnIndex = NextAlive(turnIndex);
			}
		} else if (specialReturnIndex >= 0) {
			// End Special Election
			target = specialReturnIndex;
			specialReturnIndex = -1;
		} else {
			// End and Start of Regular Election
			target = NextAlive(turnIndex);
		}
		turnIndex = target;
		chancellorIndex = -1;
		phase = GamePhase.NOMINATE;
		turnNum++;

		ScheduleCallback(() => {
			lock (players) {
				if (state != GameState.ACTIVE) return;

				InitializeTarget(CanNominate);
			}
		}, 25);
	}

	int NextAlive(int start) {
		var i = start;
		do {
			if (++i == playerInfo.Count) {
				i = 0;
			}
		} while (i != start && playerInfo[i].executed);
		return i;
	}
}

enum GamePhase {
	NOMINATE,
	ELECT,
	LEGISLATIVE_DISCARD,
	LEGISLATIVE_ENACT,
	LEGISLATIVE_VETO,
	EXECUTIVE_INVESTIGATE,
	EXECUTIVE_SPECIAL,
	EXECUTIVE_EXECUTE,
	// server-only phases below
	END,
	END_EARLY,
}

enum SecretRole : byte {
	LIBERAL,
	FASCIST,
	HITLER,
}

enum Policy : byte {
	LIBERAL,
	FASCIST,
}
