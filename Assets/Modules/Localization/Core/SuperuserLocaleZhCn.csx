/// <summary>Simplified Chinese (zh-cn) translations for the Superuser admin menu, loaded on demand.</summary>
public static class SuperuserLocaleZhCn
{
	public static void Fill( Dictionary<string, string> d )
	{
		Nav( d );
		Actions( d );
		Home( d );
		Players( d );
		PlayersProfile( d );
		Bans( d );
		Commands( d );
		Settings( d );
		Ranks( d );
		Logs( d );
		Modules( d );
		CAnticheat( d );
		CAnticheatChecks( d );
		PrefixesAndMaps( d );
		Common( d );
	}

	static void Nav( Dictionary<string, string> d )
	{
		d["Home"] = "首页";
		d["Players"] = "玩家";
		d["Bans"] = "封禁";
		d["Commands"] = "命令";
		d["Settings"] = "设置";
		d["Ranks"] = "权限组";
		d["Logs"] = "日志";
		d["Modules"] = "模块";
		d["Maps"] = "地图";
		d["Prefixes"] = "前缀";
		d["CAnticheat"] = "CAnticheat";
		d["Search"] = "搜索";
		d["Search sections, players, commands and settings"] = "搜索页面、玩家、命令和设置";
		d["Go to a section, player, command or setting"] = "跳转到页面、玩家、命令或设置";
		d["In its own window: click to bring it to the front"] = "已在独立窗口打开：点击置顶";
		d["Bring it back here"] = "移回主窗口";
		d["This section is already in its own window."] = "此页面已在独立窗口中打开。";
		d["This section stopped working"] = "此页面已停止工作";
	}

	static void Actions( Dictionary<string, string> d )
	{
		d["Save"] = "保存";
		d["Cancel"] = "取消";
		d["Close"] = "关闭";
		d["Delete"] = "删除";
		d["Remove"] = "移除";
		d["Add"] = "添加";
		d["Reset"] = "重置";
		d["Revert"] = "还原";
		d["Retry"] = "重试";
		d["Undo"] = "撤销";
		d["Redo"] = "重做";
		d["Open"] = "打开";
		d["Copy"] = "复制";
		d["Clear"] = "清空";
		d["Clear filters"] = "清除筛选";
		d["Export"] = "导出";
		d["Import"] = "导入";
		d["Refresh"] = "刷新";
		d["Pin"] = "置顶固定";
		d["Unpin"] = "取消固定";
		d["Maximise"] = "最大化";
		d["Minimise"] = "最小化";
		d["Restore"] = "恢复";
		d["Show it"] = "显示";
	}

	static void Home( Dictionary<string, string> d )
	{
		d["Server"] = "服务器";
		d["Map"] = "地图";
		d["Uptime"] = "运行时间";
		d["Staff online"] = "在线管理员";
		d["Needs you"] = "待处理事项";
		d["Nothing needs you right now"] = "目前没有待处理事项";
		d["Open reports"] = "未处理举报";
		d["Open reports ({0})"] = "未处理举报（{0}）";
		d["Handle"] = "处理";
		d["Dismiss"] = "忽略";
		d["Recent activity"] = "近期动态";
		d["All activity"] = "全部动态";
		d["No staff actions yet"] = "暂无管理操作记录";
		d["Waiting for the server"] = "正在等待服务器响应";
		d["Unnamed server"] = "未命名服务器";
		d["Open player profile"] = "打开玩家资料";
		d["Handled report #{0}"] = "已处理举报 #{0}";
		d["Dismissed report #{0}"] = "已忽略举报 #{0}";
		d["Workshop map {0}"] = "创意工坊地图 {0}";
	}

	static void Players( Dictionary<string, string> d )
	{
		d["Online"] = "在线";
		d["Recently left"] = "最近离开";
		d["Name"] = "名称";
		d["Rank"] = "权限组";
		d["Ping"] = "延迟";
		d["State"] = "状态";
		d["Playtime"] = "游玩时长";
		d["Steam ID"] = "Steam ID";
		d["Player"] = "玩家";
		d["Players on the server now"] = "当前在线玩家";
		d["Nobody is online"] = "当前无人在线";
		d["Nobody left lately"] = "最近无人离开";
		d["Open profile"] = "查看资料";
		d["Back to the players"] = "返回玩家列表";
		d["Copy name"] = "复制名称";
		d["Copy Steam ID"] = "复制 Steam ID";
		d["Kick"] = "踢出";
		d["Ban"] = "封禁";
		d["Gag"] = "语音禁言";
		d["Warn"] = "警告";
		d["Ban permanently"] = "永久封禁";
		d["Reason"] = "原因";
		d["Recent reasons"] = "常用原因";
		d["Add note"] = "添加备注";
		d["Notes"] = "备注";
		d["Warnings"] = "警告记录";
		d["History"] = "历史记录";
		d["Moderation"] = "处罚管理";
	}

	static void PlayersProfile( Dictionary<string, string> d )
	{
		d["Connection"] = "连接信息";
		d["First seen"] = "首次加入";
		d["Last seen"] = "最后在线";
		d["Sessions"] = "会话次数";
		d["Earlier names"] = "曾用名";
		d["Linked accounts"] = "关联账号";
		d["Ban-evasion score"] = "绕封风险分";
		d["Anticheat flags"] = "反作弊标记";
		d["In force"] = "生效中";
		d["Expired"] = "已过期";
		d["Lifted"] = "已解除";
		d["Never seen here"] = "从未在此服务器出现";
		d["No actions"] = "无可用操作";
		d["No ban or gag in force."] = "当前无生效中的封禁或禁言。";
		d["No flags."] = "无反作弊标记。";
		d["No linked accounts."] = "无关联账号。";
		d["No notes."] = "暂无备注。";
		d["Nothing on record."] = "暂无记录。";
		d["You can't act on this player"] = "你无法对该玩家执行操作";
		d["Loading player"] = "正在加载玩家信息";
		d["Unknown player"] = "未知玩家";
	}

	static void Bans( Dictionary<string, string> d )
	{
		d["Bans and gags"] = "封禁与语音禁言";
		d["Gags"] = "语音禁言";
		d["All"] = "全部";
		d["Kind"] = "类型";
		d["By"] = "执行者";
		d["When"] = "时间";
		d["Length"] = "时长";
		d["Time left"] = "剩余时间";
		d["Permanent"] = "永久";
		d["Never ends"] = "永不过期";
		d["Lift"] = "解除";
		d["Lift ban"] = "解除封禁";
		d["Ungag"] = "解除禁言";
		d["Lifting…"] = "正在解除…";
		d["Reason (optional)"] = "原因（可选）";
		d["Open player"] = "查看玩家";
		d["Show in logs"] = "在日志中查看";
		d["Search name, Steam ID, reason or issuer"] = "搜索名称、Steam ID、原因或执行者";
		d["No bans or gags match."] = "没有匹配的封禁或禁言记录。";
		d["No one is banned or gagged."] = "当前没有被封禁或禁言的玩家。";
		d["You can't see bans or gags."] = "你没有权限查看封禁或禁言列表。";
	}

	static void Commands( Dictionary<string, string> d )
	{
		d["Type a command"] = "输入命令";
		d["Type a command; Enter runs it"] = "输入命令，按 Enter 执行";
		d["Tab completes   Enter runs   Esc closes"] = "Tab 补全   Enter 执行   Esc 关闭";
		d["Search commands"] = "搜索命令";
		d["Pick a command on the left."] = "请在左侧选择一条命令。";
		d["No command matches."] = "没有匹配的命令。";
		d["No commands you can run."] = "没有可执行的命令。";
		d["No command starts like that."] = "没有以此开头的命令。";
		d["Command bar key"] = "命令栏快捷键";
		d["Optional"] = "可选";
		d["For good"] = "永久";
		d["Any text"] = "任意文本";
		d["A number"] = "数字";
		d["A whole number"] = "整数";
		d["Name or Steam ID"] = "名称或 Steam ID";
		d["Running…"] = "正在执行…";
		d["Done."] = "完成。";
		d["Undone."] = "已撤销。";
		d["It didn't work."] = "执行失败。";
	}

	static void Settings( Dictionary<string, string> d )
	{
		d["Menu"] = "菜单";
		d["Yours alone: kept on this machine."] = "仅限本地：保存在当前设备上。";
		d["Menu key"] = "菜单快捷键";
		d["Tap it to open or close the menu. Function keys belong to the game."] = "轻按打开或关闭菜单。F1–F12 功能键由游戏保留。";
		d["Hold the key to peek"] = "长按快速查看";
		d["Holding the menu key opens the menu until you let go."] = "按住菜单键打开菜单，松开后自动关闭。";
		d["Freeze movement while open"] = "打开菜单时锁定移动";
		d["Off: you can still walk with the menu open."] = "关闭后，打开菜单时仍可自由移动。";
		d["Reduce motion"] = "减弱动态效果";
		d["Fades instead of movement; no glows or counting."] = "用淡入淡出代替位移，关闭高亮闪烁和数字滚动。";
		d["Search settings"] = "搜索设置";
		d["Language"] = "语言";
		d["Default language"] = "默认语言";
		d["Menu language for admins who have not picked their own."] = "未自行选择语言的管理员所使用的默认菜单语言。";
		d["Audit"] = "审计";
		d["Days of audit log kept"] = "审计日志保留天数";
		d["Ban evasion"] = "反绕封";
		d["Days identities are kept"] = "身份记录保留天数";
		d["Alert staff from score"] = "触发提醒的风险分";
		d["Kick from score"] = "自动踢出的风险分";
		d["Join alerts"] = "进服提醒";
		d["Alert staff about returning offenders"] = "违规玩家重返服务器时提醒管理员";
		d["Look back days"] = "回溯天数";
		d["How to appeal a ban"] = "封禁申诉说明";
	}

	static void Ranks( Dictionary<string, string> d )
	{
		d["New rank"] = "新建权限组";
		d["Create rank"] = "创建权限组";
		d["Delete rank"] = "删除权限组";
		d["Give rank"] = "授予权限组";
		d["Change rank"] = "更改权限组";
		d["Remove from rank"] = "移出权限组";
		d["Immunity"] = "免疫等级";
		d["Inherits"] = "继承自";
		d["Inherit a rank"] = "继承权限组";
		d["Members"] = "成员";
		d["Permissions"] = "权限";
		d["Limits"] = "上限";
		d["Direct"] = "直接授权";
		d["Check access"] = "检查权限";
		d["Allow"] = "允许";
		d["Allowed"] = "已允许";
		d["Deny"] = "拒绝";
		d["Denied"] = "已拒绝";
		d["Granted"] = "已拥有";
		d["Not granted"] = "未拥有";
		d["No limit"] = "无限制";
		d["Longest ban"] = "最长封禁时长";
		d["Longest gag"] = "最长禁言时长";
		d["Search members"] = "搜索成员";
		d["Search permissions"] = "搜索权限";
	}

	static void Logs( Dictionary<string, string> d )
	{
		d["Audit log"] = "审计日志";
		d["Connections"] = "连接记录";
		d["Kills"] = "击杀记录";
		d["Spawns"] = "生成记录";
		d["Tools"] = "工具记录";
		d["Actor"] = "操作者";
		d["Target"] = "目标";
		d["Command"] = "命令";
		d["Outcome"] = "结果";
		d["Details"] = "详情";
		d["Range"] = "时间范围";
		d["Time (UTC)"] = "时间（UTC）";
		d["Any command"] = "任意命令";
		d["Any outcome"] = "任意结果";
		d["Last 24 hours"] = "最近 24 小时";
		d["Last 7 days"] = "最近 7 天";
		d["Last 30 days"] = "最近 30 天";
		d["Everything kept"] = "全部保留记录";
		d["Success"] = "成功";
		d["Failed"] = "失败";
		d["Refused"] = "已拒绝";
		d["No change"] = "无变化";
		d["Retention and export"] = "保留与导出";
	}

	static void Modules( Dictionary<string, string> d )
	{
		d["Module"] = "模块";
		d["Source"] = "来源";
		d["Version"] = "版本";
		d["Author"] = "作者";
		d["Added"] = "提供内容";
		d["Bundled"] = "内置";
		d["Workshop"] = "创意工坊";
		d["Running"] = "运行中";
		d["On"] = "开启";
		d["Off"] = "关闭";
		d["Not installed"] = "未安装";
		d["Needs"] = "依赖";
		d["Needed by"] = "被依赖于";
		d["Documentation"] = "文档";
		d["Read its guide"] = "阅读指南";
		d["Back to all modules"] = "返回全部模块";
		d["Search modules"] = "搜索模块";
		d["No modules are installed"] = "未安装任何模块";
	}

	static void CAnticheat( Dictionary<string, string> d )
	{
		d["Check"] = "检测项";
		d["Flags 24h"] = "24 小时标记";
		d["Last flag"] = "最近标记";
		d["Recent flags"] = "近期标记";
		d["No flags yet"] = "暂无标记";
		d["Evidence"] = "证据";
		d["Options"] = "选项";
		d["CAnticheat options"] = "CAnticheat 选项";
		d["Sensitivity"] = "灵敏度";
		d["Lenient"] = "宽松";
		d["Standard"] = "标准";
		d["Strict"] = "严格";
		d["Custom"] = "自定义";
		d["Action"] = "处理方式";
		d["Strikes"] = "违规次数";
		d["Dry run"] = "试运行模式";
		d["Silent"] = "静默模式";
		d["Alerts"] = "提醒";
		d["Advanced"] = "高级";
		d["Screenshots"] = "截图";
		d["Open screenshot"] = "查看截图";
		d["Export and import"] = "导出与导入";
		d["Last 30 seconds"] = "最近 30 秒";
		d["Every check rests (CAnticheat off)."] = "所有检测已暂停（CAnticheat 已关闭）。";
	}

	static void CAnticheatChecks( Dictionary<string, string> d )
	{
		d["Aimbot"] = "自瞄";
		d["pSilent"] = "pSilent";
		d["Silent aim"] = "静默自瞄";
		d["Triggerbot"] = "自动扳机";
		d["ESP / wallhack"] = "透视 / 穿墙";
		d["Ammo"] = "弹药异常";
		d["Impossible angles"] = "非法视角角度";
		d["Bait player"] = "诱饵玩家";
		d["Floods"] = "请求刷屏";
		d["Heartbeat"] = "客户端心跳";
		d["Honeypots"] = "蜜罐诱捕";
		d["Join floods"] = "连接洪泛";
		d["Lag blame"] = "卡顿归因";
		d["Names"] = "非法名称";
		d["Shot validation"] = "射击校验";
		d["No spread"] = "无扩散";
		d["Visual tampering"] = "画面篡改";
		d["Air jump"] = "空中连跳";
		d["Cameras"] = "视角相机";
		d["Prop driving"] = "道具驾驶";
		d["Fake lag"] = "伪造延迟";
		d["Fly and noclip"] = "飞行与穿墙";
		d["Physgun and carry"] = "物理枪与搬运";
		d["Ownership"] = "归属权保护";
		d["Prop kills"] = "道具击杀";
		d["Spawn and dupe guard"] = "生成与复制体防护";
		d["Speed"] = "加速检测";
		d["Prop surf"] = "道具滑翔";
		d["Teleport"] = "瞬移检测";
		d["Throw speed"] = "投掷速度";
		d["Out of world"] = "越界检测";
	}

	static void PrefixesAndMaps( Dictionary<string, string> d )
	{
		d["New prefix"] = "新建前缀";
		d["No prefix"] = "无前缀";
		d["Tag"] = "标签";
		d["Tag effect"] = "标签特效";
		d["Name effect"] = "名称特效";
		d["Effects"] = "特效";
		d["Presets"] = "预设";
		d["Preview as"] = "预览效果";
		d["Custom code"] = "自定义代码";
		d["Edit the code"] = "编辑代码";
		d["Body tag"] = "头顶/胸前铭牌";
		d["Display"] = "显示";
		d["Playing now"] = "当前地图";
		d["Change map"] = "切换地图";
		d["Change the map?"] = "确定切换地图？";
		d["Restart"] = "重新开始";
		d["Restart the map?"] = "确定重启当前地图？";
		d["Browse"] = "浏览";
		d["Favourites"] = "收藏";
		d["Recent"] = "最近使用";
		d["Popular"] = "热门";
		d["Trending"] = "趋势";
		d["Newest"] = "最新";
		d["Search sbox.game's maps"] = "搜索 sbox.game 地图";
	}

	static void Common( Dictionary<string, string> d )
	{
		d["Loading"] = "加载中";
		d["Loading…"] = "加载中…";
		d["Saving"] = "保存中";
		d["Saved"] = "已保存";
		d["Working…"] = "处理中…";
		d["Asking the server"] = "正在请求服务器";
		d["None"] = "无";
		d["Nothing"] = "无内容";
		d["Nothing matches"] = "无匹配结果";
		d["Nothing here yet"] = "这里还没有内容";
		d["No results"] = "没有结果";
		d["No players found"] = "未找到玩家";
		d["Previous page"] = "上一页";
		d["Next page"] = "下一页";
		d["Type to filter"] = "输入以筛选";
		d["Warning"] = "警告";
		d["VANISHED"] = "隐身中";
		d["Press a key"] = "请按任意键";
		d["Language set to {0}."] = "语言已切换为 {0}。";
		d["Language reset to server default ({0})."] = "语言已重置为服务器默认（{0}）。";
		d["Current language: {0} ({1}). Supported: {2}."] = "当前语言：{0}（{1}）。支持：{2}。";
		d["{0} of {1}"] = "{0} / {1}";
	}
}
