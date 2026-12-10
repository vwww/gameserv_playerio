enum MsgS2C {
	WELCOME,
	JOIN,
	LEAVE,
	RESET,
	RENAME,
	PING,
	PING_TIME,
	CHAT,
	ACTIVE,
	ROUND_WAIT,
	ROUND_INTERM,
	ROUND_START,
	READY,
	END_ROUND,
	MOVE_CONFIRM,
	MOVE_CONFIRM_FLAG0,
	MOVE_CONFIRM_FLAG1,
	MOVE_READY,
	END_TURN,
	PLAYER_ELIMINATE,
	PLAYER_ELIMINATE_EARLY = PLAYER_ELIMINATE,
	PLAYER_PRIVATE_INFO_ROLE,
	PLAYER_PRIVATE_INFO_POLICY_PRESIDENT,
	PLAYER_PRIVATE_INFO_POLICY_CHANCELLOR,
	PLAYER_PRIVATE_INFO_INVESTIGATION,
	PLAYER_PRIVATE_INFO_POLICY_PEEK,
}

enum MsgC2S {
	RESET,
	RENAME,
	PONG,
	CHAT,
	ACTIVE,
	READY,
	MOVE_SET,
	MOVE_FLAG0,
	MOVE_FLAG1,
	MOVE_READY,
	MOVE_END,
}

partial class Room {
	private partial bool ProcessMessage(Player player, ByteReader msg) {
		switch ((MsgC2S)msg.GetInt()) {
			case MsgC2S.RESET: ProcessMsgReset(player); break;
			case MsgC2S.RENAME: ProcessMsgRename(player, msg); break;
			case MsgC2S.PONG: ProcessMsgPong(player, msg); break;
			case MsgC2S.CHAT: ProcessMsgChat(player, msg); break;
			case MsgC2S.ACTIVE: ProcessMsgActive(player); break;
			case MsgC2S.READY: ProcessMsgReady(player); break;
			case MsgC2S.MOVE_SET: ProcessMsgMoveSet(player, msg); break;
			case MsgC2S.MOVE_FLAG0: ProcessMsgMoveFlag(player, msg, false); break;
			case MsgC2S.MOVE_FLAG1: ProcessMsgMoveFlag(player, msg, true); break;
			case MsgC2S.MOVE_READY: ProcessMsgMoveReady(player); break;
			case MsgC2S.MOVE_END: ProcessMsgMoveEnd(player); break;
			default: return false;
		}
		return true;
	}
}
