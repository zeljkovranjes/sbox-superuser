/// <summary>Japanese (ja) translations for the Superuser admin menu, loaded on demand.</summary>
public static class SuperuserLocaleJa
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
		d["Home"] = "ホーム";
		d["Players"] = "プレイヤー";
		d["Bans"] = "BAN一覧";
		d["Commands"] = "コマンド";
		d["Settings"] = "設定";
		d["Ranks"] = "ランク";
		d["Logs"] = "ログ";
		d["Modules"] = "モジュール";
		d["Maps"] = "マップ";
		d["Prefixes"] = "プレフィックス";
		d["CAnticheat"] = "CAnticheat";
		d["Search"] = "検索";
		d["Search sections, players, commands and settings"] = "セクション・プレイヤー・コマンド・設定を検索";
		d["Go to a section, player, command or setting"] = "セクション・プレイヤー・コマンド・設定へ移動";
		d["In its own window: click to bring it to the front"] = "別ウィンドウで表示中：クリックで前面へ";
		d["Bring it back here"] = "ここに戻す";
		d["This section is already in its own window."] = "このセクションはすでに別ウィンドウで開いています。";
		d["This section stopped working"] = "このセクションでエラーが発生しました";
	}

	static void Actions( Dictionary<string, string> d )
	{
		d["Save"] = "保存";
		d["Cancel"] = "キャンセル";
		d["Close"] = "閉じる";
		d["Delete"] = "削除";
		d["Remove"] = "外す";
		d["Add"] = "追加";
		d["Reset"] = "リセット";
		d["Revert"] = "元に戻す";
		d["Retry"] = "再試行";
		d["Undo"] = "取り消す";
		d["Redo"] = "やり直す";
		d["Open"] = "開く";
		d["Copy"] = "コピー";
		d["Clear"] = "クリア";
		d["Clear filters"] = "フィルターをクリア";
		d["Export"] = "エクスポート";
		d["Import"] = "インポート";
		d["Refresh"] = "更新";
		d["Pin"] = "ピン留め";
		d["Unpin"] = "ピン解除";
		d["Maximise"] = "最大化";
		d["Minimise"] = "最小化";
		d["Restore"] = "元のサイズに戻す";
		d["Show it"] = "表示";
	}

	static void Home( Dictionary<string, string> d )
	{
		d["Server"] = "サーバー";
		d["Map"] = "マップ";
		d["Uptime"] = "稼働時間";
		d["Staff online"] = "オンライン中のスタッフ";
		d["Needs you"] = "要対応";
		d["Nothing needs you right now"] = "現在対応が必要な項目はありません";
		d["Open reports"] = "未対応の通報";
		d["Open reports ({0})"] = "未対応の通報 ({0})";
		d["Handle"] = "対応済みにする";
		d["Dismiss"] = "却下";
		d["Recent activity"] = "最近の操作";
		d["All activity"] = "すべての操作";
		d["No staff actions yet"] = "スタッフの操作履歴はまだありません";
		d["Waiting for the server"] = "サーバーの応答を待機中";
		d["Unnamed server"] = "無名のサーバー";
		d["Open player profile"] = "プレイヤープロフィールを開く";
		d["Handled report #{0}"] = "通報 #{0} を対応済みにしました";
		d["Dismissed report #{0}"] = "通報 #{0} を却下しました";
		d["Workshop map {0}"] = "ワークショップマップ {0}";
	}

	static void Players( Dictionary<string, string> d )
	{
		d["Online"] = "オンライン";
		d["Recently left"] = "最近退出";
		d["Name"] = "名前";
		d["Rank"] = "ランク";
		d["Ping"] = "Ping";
		d["State"] = "状態";
		d["Playtime"] = "プレイ時間";
		d["Steam ID"] = "Steam ID";
		d["Player"] = "プレイヤー";
		d["Players on the server now"] = "現在サーバーにいるプレイヤー";
		d["Nobody is online"] = "オンラインのプレイヤーはいません";
		d["Nobody left lately"] = "最近退出したプレイヤーはいません";
		d["Open profile"] = "プロフィールを開く";
		d["Back to the players"] = "プレイヤー一覧へ戻る";
		d["Copy name"] = "名前をコピー";
		d["Copy Steam ID"] = "Steam IDをコピー";
		d["Kick"] = "キック";
		d["Ban"] = "BAN";
		d["Gag"] = "ボイスミュート";
		d["Warn"] = "警告";
		d["Ban permanently"] = "永久BAN";
		d["Reason"] = "理由";
		d["Recent reasons"] = "最近の理由";
		d["Add note"] = "メモを追加";
		d["Notes"] = "メモ";
		d["Warnings"] = "警告履歴";
		d["History"] = "履歴";
		d["Moderation"] = "モデレーション";
	}

	static void PlayersProfile( Dictionary<string, string> d )
	{
		d["Connection"] = "接続情報";
		d["First seen"] = "初回参加";
		d["Last seen"] = "最終確認";
		d["Sessions"] = "セッション数";
		d["Earlier names"] = "過去の名前";
		d["Linked accounts"] = "関連アカウント";
		d["Ban-evasion score"] = "BAN回避スコア";
		d["Anticheat flags"] = "アンチチート検知";
		d["In force"] = "有効";
		d["Expired"] = "期限切れ";
		d["Lifted"] = "解除済み";
		d["Never seen here"] = "参加記録なし";
		d["No actions"] = "操作不可";
		d["No ban or gag in force."] = "有効なBANやボイスミュートはありません。";
		d["No flags."] = "検知はありません。";
		d["No linked accounts."] = "関連アカウントはありません。";
		d["No notes."] = "メモはありません。";
		d["Nothing on record."] = "記録はありません。";
		d["You can't act on this player"] = "このプレイヤーに対して操作できません";
		d["Loading player"] = "プレイヤー情報を読み込み中";
		d["Unknown player"] = "不明なプレイヤー";
	}

	static void Bans( Dictionary<string, string> d )
	{
		d["Bans and gags"] = "BANとボイスミュート";
		d["Gags"] = "ボイスミュート";
		d["All"] = "すべて";
		d["Kind"] = "種別";
		d["By"] = "実行者";
		d["When"] = "日時";
		d["Length"] = "期間";
		d["Time left"] = "残り時間";
		d["Permanent"] = "永久";
		d["Never ends"] = "無期限";
		d["Lift"] = "解除";
		d["Lift ban"] = "BAN解除";
		d["Ungag"] = "ミュート解除";
		d["Lifting…"] = "解除中…";
		d["Reason (optional)"] = "理由（任意）";
		d["Open player"] = "プレイヤーを開く";
		d["Show in logs"] = "ログで表示";
		d["Search name, Steam ID, reason or issuer"] = "名前・Steam ID・理由・実行者で検索";
		d["No bans or gags match."] = "一致するBANまたはボイスミュートはありません。";
		d["No one is banned or gagged."] = "BANまたはボイスミュート中のプレイヤーはいません。";
		d["You can't see bans or gags."] = "BAN・ボイスミュート一覧を閲覧する権限がありません。";
	}

	static void Commands( Dictionary<string, string> d )
	{
		d["Type a command"] = "コマンドを入力";
		d["Type a command; Enter runs it"] = "コマンドを入力（Enterで実行）";
		d["Tab completes   Enter runs   Esc closes"] = "Tab 補完   Enter 実行   Esc 閉じる";
		d["Search commands"] = "コマンドを検索";
		d["Pick a command on the left."] = "左からコマンドを選択してください。";
		d["No command matches."] = "一致するコマンドはありません。";
		d["No commands you can run."] = "実行できるコマンドがありません。";
		d["No command starts like that."] = "その文字で始まるコマンドはありません。";
		d["Command bar key"] = "コマンドバーのキー";
		d["Optional"] = "任意";
		d["For good"] = "無期限";
		d["Any text"] = "任意のテキスト";
		d["A number"] = "数値";
		d["A whole number"] = "整数";
		d["Name or Steam ID"] = "名前またはSteam ID";
		d["Running…"] = "実行中…";
		d["Done."] = "完了しました。";
		d["Undone."] = "取り消しました。";
		d["It didn't work."] = "実行できませんでした。";
	}

	static void Settings( Dictionary<string, string> d )
	{
		d["Menu"] = "メニュー";
		d["Yours alone: kept on this machine."] = "個人設定：このPCにのみ保存されます。";
		d["Menu key"] = "メニューキー";
		d["Tap it to open or close the menu. Function keys belong to the game."] = "短押しでメニューを開閉します。F1〜F12キーはゲーム専用です。";
		d["Hold the key to peek"] = "長押しで一時表示";
		d["Holding the menu key opens the menu until you let go."] = "メニューキーを押している間だけメニューを開きます。";
		d["Freeze movement while open"] = "メニュー表示中は移動を停止";
		d["Off: you can still walk with the menu open."] = "オフにするとメニューを開いたまま歩けます。";
		d["Reduce motion"] = "アニメーションを抑える";
		d["Fades instead of movement; no glows or counting."] = "スライド移動の代わりにフェードを使い、発光や数値アニメーションを省きます。";
		d["Search settings"] = "設定を検索";
		d["Language"] = "言語";
		d["Default language"] = "デフォルト言語";
		d["Menu language for admins who have not picked their own."] = "個別に言語を選んでいない管理者に使うメニュー言語。";
		d["Audit"] = "監査ログ";
		d["Days of audit log kept"] = "監査ログの保存日数";
		d["Ban evasion"] = "BAN回避対策";
		d["Days identities are kept"] = "識別情報の保存日数";
		d["Alert staff from score"] = "スタッフ通知スコア";
		d["Kick from score"] = "自動キックスコア";
		d["Join alerts"] = "参加アラート";
		d["Alert staff about returning offenders"] = "過去の違反者の再参加をスタッフに通知";
		d["Look back days"] = "参照期間（日数）";
		d["How to appeal a ban"] = "BAN異議申し立て案内";
	}

	static void Ranks( Dictionary<string, string> d )
	{
		d["New rank"] = "新規ランク";
		d["Create rank"] = "ランクを作成";
		d["Delete rank"] = "ランクを削除";
		d["Give rank"] = "ランクを付与";
		d["Change rank"] = "ランクを変更";
		d["Remove from rank"] = "ランクを外す";
		d["Immunity"] = "免疫レベル";
		d["Inherits"] = "継承元";
		d["Inherit a rank"] = "ランクを継承";
		d["Members"] = "メンバー";
		d["Permissions"] = "権限";
		d["Limits"] = "上限";
		d["Direct"] = "個別権限";
		d["Check access"] = "権限を確認";
		d["Allow"] = "許可";
		d["Allowed"] = "許可済み";
		d["Deny"] = "拒否";
		d["Denied"] = "拒否済み";
		d["Granted"] = "付与あり";
		d["Not granted"] = "付与なし";
		d["No limit"] = "上限なし";
		d["Longest ban"] = "最大BAN期間";
		d["Longest gag"] = "最大ミュート期間";
		d["Search members"] = "メンバーを検索";
		d["Search permissions"] = "権限を検索";
	}

	static void Logs( Dictionary<string, string> d )
	{
		d["Audit log"] = "監査ログ";
		d["Connections"] = "接続";
		d["Kills"] = "キル";
		d["Spawns"] = "スポーン";
		d["Tools"] = "ツール";
		d["Actor"] = "実行者";
		d["Target"] = "対象";
		d["Command"] = "コマンド";
		d["Outcome"] = "結果";
		d["Details"] = "詳細";
		d["Range"] = "期間";
		d["Time (UTC)"] = "時刻 (UTC)";
		d["Any command"] = "すべてのコマンド";
		d["Any outcome"] = "すべての結果";
		d["Last 24 hours"] = "過去24時間";
		d["Last 7 days"] = "過去7日間";
		d["Last 30 days"] = "過去30日間";
		d["Everything kept"] = "保存済みのすべて";
		d["Success"] = "成功";
		d["Failed"] = "失敗";
		d["Refused"] = "拒否";
		d["No change"] = "変更なし";
		d["Retention and export"] = "保持期間とエクスポート";
	}

	static void Modules( Dictionary<string, string> d )
	{
		d["Module"] = "モジュール";
		d["Source"] = "提供元";
		d["Version"] = "バージョン";
		d["Author"] = "作者";
		d["Added"] = "追加機能";
		d["Bundled"] = "標準搭載";
		d["Workshop"] = "ワークショップ";
		d["Running"] = "稼働中";
		d["On"] = "オン";
		d["Off"] = "オフ";
		d["Not installed"] = "未インストール";
		d["Needs"] = "依存先";
		d["Needed by"] = "依存元";
		d["Documentation"] = "ドキュメント";
		d["Read its guide"] = "ガイドを読む";
		d["Back to all modules"] = "すべてのモジュールへ戻る";
		d["Search modules"] = "モジュールを検索";
		d["No modules are installed"] = "インストール済みのモジュールはありません";
	}

	static void CAnticheat( Dictionary<string, string> d )
	{
		d["Check"] = "検知項目";
		d["Flags 24h"] = "24時間検知数";
		d["Last flag"] = "最新検知";
		d["Recent flags"] = "最近の検知";
		d["No flags yet"] = "検知はまだありません";
		d["Evidence"] = "証拠";
		d["Options"] = "オプション";
		d["CAnticheat options"] = "CAnticheat オプション";
		d["Sensitivity"] = "感度";
		d["Lenient"] = "緩め";
		d["Standard"] = "標準";
		d["Strict"] = "厳格";
		d["Custom"] = "カスタム";
		d["Action"] = "対処";
		d["Strikes"] = "違反回数";
		d["Dry run"] = "テスト実行";
		d["Silent"] = "サイレント";
		d["Alerts"] = "通知";
		d["Advanced"] = "詳細設定";
		d["Screenshots"] = "スクリーンショット";
		d["Open screenshot"] = "スクリーンショットを開く";
		d["Export and import"] = "エクスポートとインポート";
		d["Last 30 seconds"] = "直近30秒";
		d["Every check rests (CAnticheat off)."] = "すべての検知が停止中です（CAnticheat オフ）。";
	}

	static void CAnticheatChecks( Dictionary<string, string> d )
	{
		d["Aimbot"] = "エイムボット";
		d["pSilent"] = "pSilent";
		d["Silent aim"] = "サイレントエイム";
		d["Triggerbot"] = "トリガーボット";
		d["ESP / wallhack"] = "ESP / ウォールハック";
		d["Ammo"] = "弾薬異常";
		d["Impossible angles"] = "不正な視点角度";
		d["Bait player"] = "おとりプレイヤー";
		d["Floods"] = "リクエスト連打";
		d["Heartbeat"] = "ハートビート";
		d["Honeypots"] = "ハニーポット";
		d["Join floods"] = "接続フラッド";
		d["Lag blame"] = "ラグ発生源判定";
		d["Names"] = "不正な名前";
		d["Shot validation"] = "射撃検証";
		d["No spread"] = "無拡散";
		d["Visual tampering"] = "描画改ざん";
		d["Air jump"] = "空中ジャンプ";
		d["Cameras"] = "カメラ操作";
		d["Prop driving"] = "プロップ操作";
		d["Fake lag"] = "フェイクラグ";
		d["Fly and noclip"] = "飛行・ノークリップ";
		d["Physgun and carry"] = "フィズガン・運搬";
		d["Ownership"] = "所有権保護";
		d["Prop kills"] = "プロップキル";
		d["Spawn and dupe guard"] = "スポーン・デュプ保護";
		d["Speed"] = "移動速度異常";
		d["Prop surf"] = "プロップサーフ";
		d["Teleport"] = "テレポート";
		d["Throw speed"] = "投擲速度";
		d["Out of world"] = "マップ外移動";
	}

	static void PrefixesAndMaps( Dictionary<string, string> d )
	{
		d["New prefix"] = "新規プレフィックス";
		d["No prefix"] = "プレフィックスなし";
		d["Tag"] = "タグ";
		d["Tag effect"] = "タグエフェクト";
		d["Name effect"] = "名前エフェクト";
		d["Effects"] = "エフェクト";
		d["Presets"] = "プリセット";
		d["Preview as"] = "プレビュー対象";
		d["Custom code"] = "カスタムコード";
		d["Edit the code"] = "コードを編集";
		d["Body tag"] = "ボディタグ";
		d["Display"] = "表示";
		d["Playing now"] = "プレイ中";
		d["Change map"] = "マップを変更";
		d["Change the map?"] = "マップを変更しますか？";
		d["Restart"] = "リスタート";
		d["Restart the map?"] = "マップをリスタートしますか？";
		d["Browse"] = "探す";
		d["Favourites"] = "お気に入り";
		d["Recent"] = "最近";
		d["Popular"] = "人気";
		d["Trending"] = "急上昇";
		d["Newest"] = "新着";
		d["Search sbox.game's maps"] = "sbox.gameのマップを検索";
	}

	static void Common( Dictionary<string, string> d )
	{
		d["Loading"] = "読み込み中";
		d["Loading…"] = "読み込み中…";
		d["Saving"] = "保存中";
		d["Saved"] = "保存済み";
		d["Working…"] = "処理中…";
		d["Asking the server"] = "サーバーに問い合わせ中";
		d["None"] = "なし";
		d["Nothing"] = "なし";
		d["Nothing matches"] = "一致する項目がありません";
		d["Nothing here yet"] = "まだ何もありません";
		d["No results"] = "結果がありません";
		d["No players found"] = "プレイヤーが見つかりません";
		d["Previous page"] = "前のページ";
		d["Next page"] = "次のページ";
		d["Type to filter"] = "入力して絞り込み";
		d["Warning"] = "警告";
		d["VANISHED"] = "透明化中";
		d["Press a key"] = "キーを押してください";
		d["Language set to {0}."] = "言語を {0} に変更しました。";
		d["Language reset to server default ({0})."] = "言語をサーバーのデフォルト ({0}) に戻しました。";
		d["Current language: {0} ({1}). Supported: {2}."] = "現在の言語: {0} ({1})。対応言語: {2}。";
		d["{0} of {1}"] = "{0} / {1}";
	}
}
