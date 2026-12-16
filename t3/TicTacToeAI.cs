readonly struct TicTacToeAI {
	readonly TicTacToe t3;
	readonly bool optChecked;
	readonly bool optInverted;
	readonly Dictionary<int, State> memo = new();

	public TicTacToeAI(TicTacToe t3, bool optChecked, bool optInverted) {
		this.t3 = t3;
		this.optChecked = optChecked;
		this.optInverted = optInverted;
		BuildTables(0, 0, 1);
	}

	void BuildTables(int state, int depth, int mark) {
		if (memo.ContainsKey(state)) {
			return;
		}

		var win = CheckWin(state, depth);
		if (win != 0) {
			memo[state] = new State { terminal = true, flags = (byte)(1 << (win - 1)) };
			return;
		}

		var markNext = mark ^ 3;
		var depthNext = depth + 1;

		byte endFlags = 0;
		for (var i = 0; i < 9; i++) {
			var stateNext = state | (mark << (i << 1));
			if (ValidMove(state, i, stateNext, depthNext)) {
				BuildTables(stateNext, depthNext, markNext);
				endFlags |= memo[stateNext].flags;
			}
		}

		var terminal = endFlags == 0;
		if (terminal) {
			endFlags = (byte)(((depthNext & 1) ^ (optInverted ? 1 : 0)) + 1);
		}
		memo[state] = new State { terminal = terminal, flags = endFlags };
	}

	readonly bool ValidMove(int state, int move, int stateNext, int depthNext) =>
		((state >> (move << 1)) & 3) == 0
		&& (!optChecked
			|| (optInverted
				? !t3.IsWin(stateNext, (depthNext & 1) == 0)
				: !t3.IsNearWin(stateNext, (depthNext & 1) != 0)));

	readonly int CheckWin(int state, int depth) {
		return depth switch {
			_ when t3.IsWin(state, (depth & 1) == 0) => 1 << ((depth & 1) ^ 1),
			9 => 3,
			_ => 0,
		};
	}

	public readonly int CheckResult(int state) {
		var flags = memo[state].flags;
		return flags switch {
			1 or 2 => flags,
			4 => 3,
			_ => 0,
		};
	}

	struct State {
		public bool terminal;
		public byte flags;
	}
}
