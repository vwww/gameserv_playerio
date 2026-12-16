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
			memo[state] = new State {
				terminal = true,
				endFlags = (byte)(1 << (win - 1)),
				bestValue = (sbyte)(win == 3 ? 0 : optInverted ? 1 : -1),
				bestDepth = (byte)depth,
				moves = null,
			};
			return;
		}

		var markNext = mark ^ 3;
		var depthNext = depth + 1;

		byte endFlags = 0;
		sbyte bestValue = -1;
		byte bestDepth = 0;
		var moves = new List<int>();
		for (var i = 0; i < 9; i++) {
			var stateNext = state | (mark << (i << 1));
			if (!ValidMove(state, i, stateNext, depthNext)) {
				continue;
			}

			BuildTables(stateNext, depthNext, markNext);
			var next = memo[stateNext];
			endFlags |= next.endFlags;

			var value = (sbyte)-next.bestValue;
			if (bestValue < value || (value == bestValue && (value < 0 ? bestDepth <= next.bestDepth : bestDepth >= next.bestDepth))) {
				if (bestValue != value || bestDepth != next.bestDepth) {
					bestValue = value;
					bestDepth = next.bestDepth;
					moves.Clear();
				}
				moves.Add(i);
			}
		}

		var terminal = endFlags == 0;
		if (terminal) {
			endFlags = (byte)((depthNext & 1) + 1);
			bestValue = -1;
			bestDepth = (byte)depth;
		}
		memo[state] = new State {
			terminal = terminal,
			endFlags = endFlags,
			bestValue = bestValue,
			bestDepth = bestDepth,
			moves = terminal ? null : moves.ToArray(),
		};
	}

	readonly bool ValidMove(int state, int move, int stateNext, int depthNext) =>
		((state >> (move << 1)) & 3) == 0
		&& (!optChecked
			|| (optInverted
				? !t3.IsWin(stateNext, (depthNext & 1) == 0)
				: !t3.IsNearWin(stateNext, (depthNext & 1) != 0)));

	readonly int CheckWin(int state, int depth) {
		return depth switch {
			_ when t3.IsWin(state, (depth & 1) == 0) => ((depth & 1) ^ (optInverted ? 0 : 1)) + 1,
			9 => 3,
			_ => 0,
		};
	}

	public readonly int CheckResult(int state) {
		var flags = memo[state].endFlags;
		return flags switch {
			1 or 2 => flags,
			4 => 3,
			_ => 0,
		};
	}

	public readonly int[] GetMoves(int state) {
		return memo[state].moves;
	}

	struct State {
		public bool terminal;
		public byte endFlags;
		public sbyte bestValue;
		public byte bestDepth;
		public int[] moves;
	}
}
