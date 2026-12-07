/// <summary>Korean (ko) translations for the Superuser admin menu, loaded on demand.</summary>
public static class SuperuserLocaleKo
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
		d["Home"] = "홈";
		d["Players"] = "플레이어";
		d["Bans"] = "차단";
		d["Commands"] = "명령어";
		d["Settings"] = "설정";
		d["Ranks"] = "등급";
		d["Logs"] = "로그";
		d["Modules"] = "모듈";
		d["Maps"] = "맵";
		d["Prefixes"] = "칭호";
		d["CAnticheat"] = "CAnticheat";
		d["Search"] = "검색";
		d["Search sections, players, commands and settings"] = "섹션, 플레이어, 명령어, 설정 검색";
		d["Go to a section, player, command or setting"] = "섹션, 플레이어, 명령어 또는 설정으로 이동";
		d["In its own window: click to bring it to the front"] = "별도 창으로 열려 있음: 클릭하여 앞으로 가져오기";
		d["Bring it back here"] = "여기로 되돌리기";
		d["This section is already in its own window."] = "이 섹션은 이미 별도의 창에서 열려 있습니다.";
		d["This section stopped working"] = "이 섹션이 작동하지 않습니다";
	}

	static void Actions( Dictionary<string, string> d )
	{
		d["Save"] = "저장";
		d["Cancel"] = "취소";
		d["Close"] = "닫기";
		d["Delete"] = "삭제";
		d["Remove"] = "제거";
		d["Add"] = "추가";
		d["Reset"] = "초기화";
		d["Revert"] = "되돌리기";
		d["Retry"] = "다시 시도";
		d["Undo"] = "실행 취소";
		d["Redo"] = "다시 실행";
		d["Open"] = "열기";
		d["Copy"] = "복사";
		d["Clear"] = "지우기";
		d["Clear filters"] = "필터 초기화";
		d["Export"] = "내보내기";
		d["Import"] = "가져오기";
		d["Refresh"] = "새로고침";
		d["Pin"] = "고정";
		d["Unpin"] = "고정 해제";
		d["Maximise"] = "최대화";
		d["Minimise"] = "최소화";
		d["Restore"] = "복원";
		d["Show it"] = "보기";
	}

	static void Home( Dictionary<string, string> d )
	{
		d["Server"] = "서버";
		d["Map"] = "맵";
		d["Uptime"] = "가동 시간";
		d["Staff online"] = "접속 중인 관리자";
		d["Needs you"] = "확인 필요";
		d["Nothing needs you right now"] = "지금 처리할 항목이 없습니다";
		d["Open reports"] = "미처리 신고";
		d["Open reports ({0})"] = "미처리 신고 ({0})";
		d["Handle"] = "처리";
		d["Dismiss"] = "기각";
		d["Recent activity"] = "최근 활동";
		d["All activity"] = "전체 활동";
		d["No staff actions yet"] = "아직 관리자 기록이 없습니다";
		d["Waiting for the server"] = "서버 응답 대기 중";
		d["Unnamed server"] = "이름 없는 서버";
		d["Open player profile"] = "플레이어 프로필 열기";
		d["Handled report #{0}"] = "신고 #{0} 처리 완료";
		d["Dismissed report #{0}"] = "신고 #{0} 기각됨";
		d["Workshop map {0}"] = "창작마당 맵 {0}";
	}

	static void Players( Dictionary<string, string> d )
	{
		d["Online"] = "온라인";
		d["Recently left"] = "최근 퇴장";
		d["Name"] = "이름";
		d["Rank"] = "등급";
		d["Ping"] = "핑";
		d["State"] = "상태";
		d["Playtime"] = "플레이 시간";
		d["Steam ID"] = "Steam ID";
		d["Player"] = "플레이어";
		d["Players on the server now"] = "현재 서버 접속자";
		d["Nobody is online"] = "접속 중인 플레이어가 없습니다";
		d["Nobody left lately"] = "최근 퇴장한 플레이어가 없습니다";
		d["Open profile"] = "프로필 열기";
		d["Back to the players"] = "플레이어 목록으로";
		d["Copy name"] = "이름 복사";
		d["Copy Steam ID"] = "Steam ID 복사";
		d["Kick"] = "추방";
		d["Ban"] = "차단";
		d["Gag"] = "음성 차단";
		d["Warn"] = "경고";
		d["Ban permanently"] = "영구 차단";
		d["Reason"] = "사유";
		d["Recent reasons"] = "최근 사유";
		d["Add note"] = "메모 추가";
		d["Notes"] = "메모";
		d["Warnings"] = "경고 내역";
		d["History"] = "기록";
		d["Moderation"] = "제재";
	}

	static void PlayersProfile( Dictionary<string, string> d )
	{
		d["Connection"] = "연결 정보";
		d["First seen"] = "최초 접속";
		d["Last seen"] = "마지막 접속";
		d["Sessions"] = "세션 수";
		d["Earlier names"] = "이전 닉네임";
		d["Linked accounts"] = "연결된 계정";
		d["Ban-evasion score"] = "차단 우회 점수";
		d["Anticheat flags"] = "안티치트 감지";
		d["In force"] = "적용 중";
		d["Expired"] = "만료됨";
		d["Lifted"] = "해제됨";
		d["Never seen here"] = "접속 기록 없음";
		d["No actions"] = "작업 불가";
		d["No ban or gag in force."] = "적용 중인 차단이나 음성 차단이 없습니다.";
		d["No flags."] = "감지 기록이 없습니다.";
		d["No linked accounts."] = "연결된 계정이 없습니다.";
		d["No notes."] = "메모가 없습니다.";
		d["Nothing on record."] = "기록이 없습니다.";
		d["You can't act on this player"] = "이 플레이어에게 제재를 가할 수 없습니다";
		d["Loading player"] = "플레이어 불러오는 중";
		d["Unknown player"] = "알 수 없는 플레이어";
	}

	static void Bans( Dictionary<string, string> d )
	{
		d["Bans and gags"] = "차단 및 음성 차단";
		d["Gags"] = "음성 차단";
		d["All"] = "전체";
		d["Kind"] = "종류";
		d["By"] = "처리자";
		d["When"] = "일시";
		d["Length"] = "기간";
		d["Time left"] = "남은 시간";
		d["Permanent"] = "영구";
		d["Never ends"] = "만료 없음";
		d["Lift"] = "해제";
		d["Lift ban"] = "차단 해제";
		d["Ungag"] = "음성 차단 해제";
		d["Lifting…"] = "해제 중…";
		d["Reason (optional)"] = "사유 (선택)";
		d["Open player"] = "플레이어 열기";
		d["Show in logs"] = "로그에서 보기";
		d["Search name, Steam ID, reason or issuer"] = "이름, Steam ID, 사유 또는 처리자 검색";
		d["No bans or gags match."] = "일치하는 차단 또는 음성 차단이 없습니다.";
		d["No one is banned or gagged."] = "차단되거나 음성 차단된 플레이어가 없습니다.";
		d["You can't see bans or gags."] = "차단 및 음성 차단 목록을 볼 권한이 없습니다.";
	}

	static void Commands( Dictionary<string, string> d )
	{
		d["Type a command"] = "명령어 입력";
		d["Type a command; Enter runs it"] = "명령어 입력 (Enter로 실행)";
		d["Tab completes   Enter runs   Esc closes"] = "Tab 자동완성   Enter 실행   Esc 닫기";
		d["Search commands"] = "명령어 검색";
		d["Pick a command on the left."] = "왼쪽에서 명령어를 선택하세요.";
		d["No command matches."] = "일치하는 명령어가 없습니다.";
		d["No commands you can run."] = "실행할 수 있는 명령어가 없습니다.";
		d["No command starts like that."] = "해당 문자로 시작하는 명령어가 없습니다.";
		d["Command bar key"] = "명령어 바 단축키";
		d["Optional"] = "선택";
		d["For good"] = "영구";
		d["Any text"] = "임의 텍스트";
		d["A number"] = "숫자";
		d["A whole number"] = "정수";
		d["Name or Steam ID"] = "이름 또는 Steam ID";
		d["Running…"] = "실행 중…";
		d["Done."] = "완료되었습니다.";
		d["Undone."] = "실행 취소되었습니다.";
		d["It didn't work."] = "실행에 실패했습니다.";
	}

	static void Settings( Dictionary<string, string> d )
	{
		d["Menu"] = "메뉴";
		d["Yours alone: kept on this machine."] = "개인 설정: 이 PC에만 저장됩니다.";
		d["Menu key"] = "메뉴 키";
		d["Tap it to open or close the menu. Function keys belong to the game."] = "눌러서 메뉴를 열거나 닫습니다. 기능 키(F1–F12)는 게임 전용입니다.";
		d["Hold the key to peek"] = "길게 눌러 빠르게 보기";
		d["Holding the menu key opens the menu until you let go."] = "메뉴 키를 누르고 있는 동안에만 메뉴가 열립니다.";
		d["Freeze movement while open"] = "메뉴가 열려 있을 때 이동 고정";
		d["Off: you can still walk with the menu open."] = "끄면 메뉴를 연 상태에서도 이동할 수 있습니다.";
		d["Reduce motion"] = "움직임 줄이기";
		d["Fades instead of movement; no glows or counting."] = "이동 애니메이션 대신 페이드를 사용하며 강조 효과와 숫자 카운팅을 끕니다.";
		d["Search settings"] = "설정 검색";
		d["Language"] = "언어";
		d["Default language"] = "기본 언어";
		d["Menu language for admins who have not picked their own."] = "개별 언어를 선택하지 않은 관리자에게 적용되는 메뉴 언어입니다.";
		d["Audit"] = "감사";
		d["Days of audit log kept"] = "감사 로그 보관 일수";
		d["Ban evasion"] = "차단 우회";
		d["Days identities are kept"] = "식별 기록 보관 일수";
		d["Alert staff from score"] = "관리자 알림 기준 점수";
		d["Kick from score"] = "자동 추방 기준 점수";
		d["Join alerts"] = "접속 알림";
		d["Alert staff about returning offenders"] = "재방문 위반자 접속 시 관리자에게 알림";
		d["Look back days"] = "조회 기간 (일)";
		d["How to appeal a ban"] = "차단 이의 제기 안내";
	}

	static void Ranks( Dictionary<string, string> d )
	{
		d["New rank"] = "새 등급";
		d["Create rank"] = "등급 만들기";
		d["Delete rank"] = "등급 삭제";
		d["Give rank"] = "등급 부여";
		d["Change rank"] = "등급 변경";
		d["Remove from rank"] = "등급 제거";
		d["Immunity"] = "면역 등급";
		d["Inherits"] = "상속";
		d["Inherit a rank"] = "등급 상속";
		d["Members"] = "구성원";
		d["Permissions"] = "권한";
		d["Limits"] = "제한";
		d["Direct"] = "개별 권한";
		d["Check access"] = "권한 확인";
		d["Allow"] = "허용";
		d["Allowed"] = "허용됨";
		d["Deny"] = "거부";
		d["Denied"] = "거부됨";
		d["Granted"] = "부여됨";
		d["Not granted"] = "부여 안 됨";
		d["No limit"] = "제한 없음";
		d["Longest ban"] = "최대 차단 기간";
		d["Longest gag"] = "최대 음성 차단 기간";
		d["Search members"] = "구성원 검색";
		d["Search permissions"] = "권한 검색";
	}

	static void Logs( Dictionary<string, string> d )
	{
		d["Audit log"] = "감사 로그";
		d["Connections"] = "접속";
		d["Kills"] = "킬";
		d["Spawns"] = "스폰";
		d["Tools"] = "도구";
		d["Actor"] = "실행자";
		d["Target"] = "대상";
		d["Command"] = "명령어";
		d["Outcome"] = "결과";
		d["Details"] = "세부 정보";
		d["Range"] = "기간";
		d["Time (UTC)"] = "시간 (UTC)";
		d["Any command"] = "모든 명령어";
		d["Any outcome"] = "모든 결과";
		d["Last 24 hours"] = "최근 24시간";
		d["Last 7 days"] = "최근 7일";
		d["Last 30 days"] = "최근 30일";
		d["Everything kept"] = "보관된 전체";
		d["Success"] = "성공";
		d["Failed"] = "실패";
		d["Refused"] = "거부됨";
		d["No change"] = "변경 없음";
		d["Retention and export"] = "보관 및 내보내기";
	}

	static void Modules( Dictionary<string, string> d )
	{
		d["Module"] = "모듈";
		d["Source"] = "출처";
		d["Version"] = "버전";
		d["Author"] = "제작자";
		d["Added"] = "추가 기능";
		d["Bundled"] = "기본 탑재";
		d["Workshop"] = "창작마당";
		d["Running"] = "실행 중";
		d["On"] = "켜짐";
		d["Off"] = "꺼짐";
		d["Not installed"] = "미설치";
		d["Needs"] = "필수 모듈";
		d["Needed by"] = "의존 모듈";
		d["Documentation"] = "문서";
		d["Read its guide"] = "가이드 보기";
		d["Back to all modules"] = "전체 모듈로 돌아가기";
		d["Search modules"] = "모듈 검색";
		d["No modules are installed"] = "설치된 모듈이 없습니다";
	}

	static void CAnticheat( Dictionary<string, string> d )
	{
		d["Check"] = "검사 항목";
		d["Flags 24h"] = "24시간 감지";
		d["Last flag"] = "최근 감지";
		d["Recent flags"] = "최근 감지 내역";
		d["No flags yet"] = "아직 감지 내역이 없습니다";
		d["Evidence"] = "증거";
		d["Options"] = "옵션";
		d["CAnticheat options"] = "CAnticheat 옵션";
		d["Sensitivity"] = "민감도";
		d["Lenient"] = "느슨함";
		d["Standard"] = "표준";
		d["Strict"] = "엄격함";
		d["Custom"] = "사용자 지정";
		d["Action"] = "조치";
		d["Strikes"] = "누적 위반";
		d["Dry run"] = "테스트 모드";
		d["Silent"] = "무음 모드";
		d["Alerts"] = "알림";
		d["Advanced"] = "고급";
		d["Screenshots"] = "스크린샷";
		d["Open screenshot"] = "스크린샷 열기";
		d["Export and import"] = "내보내기 및 가져오기";
		d["Last 30 seconds"] = "최근 30초";
		d["Every check rests (CAnticheat off)."] = "모든 검사가 중지되었습니다 (CAnticheat 꺼짐).";
	}

	static void CAnticheatChecks( Dictionary<string, string> d )
	{
		d["Aimbot"] = "에임봇";
		d["pSilent"] = "pSilent";
		d["Silent aim"] = "사일런트 에임";
		d["Triggerbot"] = "트리거봇";
		d["ESP / wallhack"] = "ESP / 월핵";
		d["Ammo"] = "탄약 이상";
		d["Impossible angles"] = "비정상 시야각";
		d["Bait player"] = "미끼 플레이어";
		d["Floods"] = "요청 폭주";
		d["Heartbeat"] = "하트비트";
		d["Honeypots"] = "허니팟";
		d["Join floods"] = "접속 폭주";
		d["Lag blame"] = "렉 유발 감지";
		d["Names"] = "닉네임 검사";
		d["Shot validation"] = "사격 검증";
		d["No spread"] = "무반동/무탄퍼짐";
		d["Visual tampering"] = "화면 변조";
		d["Air jump"] = "공중 점프";
		d["Cameras"] = "카메라";
		d["Prop driving"] = "프롭 조종";
		d["Fake lag"] = "페이크 렉";
		d["Fly and noclip"] = "비행 및 노클립";
		d["Physgun and carry"] = "피즈건 및 운반";
		d["Ownership"] = "소유권 보호";
		d["Prop kills"] = "프롭 킬";
		d["Spawn and dupe guard"] = "스폰 및 복제 보호";
		d["Speed"] = "스피드핵";
		d["Prop surf"] = "프롭 서핑";
		d["Teleport"] = "텔레포트";
		d["Throw speed"] = "투척 속도";
		d["Out of world"] = "맵 이탈";
	}

	static void PrefixesAndMaps( Dictionary<string, string> d )
	{
		d["New prefix"] = "새 칭호";
		d["No prefix"] = "칭호 없음";
		d["Tag"] = "태그";
		d["Tag effect"] = "태그 효과";
		d["Name effect"] = "이름 효과";
		d["Effects"] = "효과";
		d["Presets"] = "프리셋";
		d["Preview as"] = "미리보기 대상";
		d["Custom code"] = "사용자 코드";
		d["Edit the code"] = "코드 편집";
		d["Body tag"] = "바디 태그";
		d["Display"] = "표시";
		d["Playing now"] = "현재 맵";
		d["Change map"] = "맵 변경";
		d["Change the map?"] = "맵을 변경할까요?";
		d["Restart"] = "재시작";
		d["Restart the map?"] = "맵을 재시작할까요?";
		d["Browse"] = "둘러보기";
		d["Favourites"] = "즐겨찾기";
		d["Recent"] = "최근";
		d["Popular"] = "인기";
		d["Trending"] = "급상승";
		d["Newest"] = "최신";
		d["Search sbox.game's maps"] = "sbox.game 맵 검색";
	}

	static void Common( Dictionary<string, string> d )
	{
		d["Loading"] = "불러오는 중";
		d["Loading…"] = "불러오는 중…";
		d["Saving"] = "저장 중";
		d["Saved"] = "저장됨";
		d["Working…"] = "처리 중…";
		d["Asking the server"] = "서버에 요청 중";
		d["None"] = "없음";
		d["Nothing"] = "없음";
		d["Nothing matches"] = "일치하는 항목 없음";
		d["Nothing here yet"] = "아직 항목이 없습니다";
		d["No results"] = "결과 없음";
		d["No players found"] = "플레이어를 찾을 수 없습니다";
		d["Previous page"] = "이전 페이지";
		d["Next page"] = "다음 페이지";
		d["Type to filter"] = "입력하여 필터링";
		d["Warning"] = "경고";
		d["VANISHED"] = "투명 상태";
		d["Press a key"] = "키를 누르세요";
		d["Language set to {0}."] = "언어가 {0}(으)로 설정되었습니다.";
		d["Language reset to server default ({0})."] = "언어가 서버 기본값({0})으로 초기화되었습니다.";
		d["Current language: {0} ({1}). Supported: {2}."] = "현재 언어: {0} ({1}). 지원 언어: {2}.";
		d["{0} of {1}"] = "{0} / {1}";
	}
}
