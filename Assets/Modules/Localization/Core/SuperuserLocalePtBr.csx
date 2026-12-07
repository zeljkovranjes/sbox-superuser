/// <summary>Brazilian Portuguese (pt-br) translations for the Superuser admin menu, loaded on demand.</summary>
public static class SuperuserLocalePtBr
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
		d["Home"] = "Início";
		d["Players"] = "Jogadores";
		d["Bans"] = "Banimentos";
		d["Commands"] = "Comandos";
		d["Settings"] = "Configurações";
		d["Ranks"] = "Cargos";
		d["Logs"] = "Registros";
		d["Modules"] = "Módulos";
		d["Maps"] = "Mapas";
		d["Prefixes"] = "Prefixos";
		d["CAnticheat"] = "CAnticheat";
		d["Search"] = "Buscar";
		d["Search sections, players, commands and settings"] = "Buscar seções, jogadores, comandos e configurações";
		d["Go to a section, player, command or setting"] = "Ir para uma seção, jogador, comando ou configuração";
		d["In its own window: click to bring it to the front"] = "Em janela própria: clique para trazer à frente";
		d["Bring it back here"] = "Trazer de volta para cá";
		d["This section is already in its own window."] = "Esta seção já está em uma janela própria.";
		d["This section stopped working"] = "Esta seção parou de funcionar";
	}

	static void Actions( Dictionary<string, string> d )
	{
		d["Save"] = "Salvar";
		d["Cancel"] = "Cancelar";
		d["Close"] = "Fechar";
		d["Delete"] = "Excluir";
		d["Remove"] = "Remover";
		d["Add"] = "Adicionar";
		d["Reset"] = "Redefinir";
		d["Revert"] = "Reverter";
		d["Retry"] = "Tentar novamente";
		d["Undo"] = "Desfazer";
		d["Redo"] = "Refazer";
		d["Open"] = "Abrir";
		d["Copy"] = "Copiar";
		d["Clear"] = "Limpar";
		d["Clear filters"] = "Limpar filtros";
		d["Export"] = "Exportar";
		d["Import"] = "Importar";
		d["Refresh"] = "Atualizar";
		d["Pin"] = "Fixar";
		d["Unpin"] = "Desafixar";
		d["Maximise"] = "Maximizar";
		d["Minimise"] = "Minimizar";
		d["Restore"] = "Restaurar";
		d["Show it"] = "Mostrar";
	}

	static void Home( Dictionary<string, string> d )
	{
		d["Server"] = "Servidor";
		d["Map"] = "Mapa";
		d["Uptime"] = "Tempo ativo";
		d["Staff online"] = "Equipe online";
		d["Needs you"] = "Precisa de atenção";
		d["Nothing needs you right now"] = "Nada precisa de atenção agora";
		d["Open reports"] = "Denúncias abertas";
		d["Open reports ({0})"] = "Denúncias abertas ({0})";
		d["Handle"] = "Resolver";
		d["Dismiss"] = "Dispensar";
		d["Recent activity"] = "Atividade recente";
		d["All activity"] = "Toda a atividade";
		d["No staff actions yet"] = "Nenhuma ação da equipe ainda";
		d["Waiting for the server"] = "Aguardando o servidor";
		d["Unnamed server"] = "Servidor sem nome";
		d["Open player profile"] = "Abrir perfil do jogador";
		d["Handled report #{0}"] = "Denúncia #{0} resolvida";
		d["Dismissed report #{0}"] = "Denúncia #{0} dispensada";
		d["Workshop map {0}"] = "Mapa da Oficina {0}";
	}

	static void Players( Dictionary<string, string> d )
	{
		d["Online"] = "Online";
		d["Recently left"] = "Saíram recentemente";
		d["Name"] = "Nome";
		d["Rank"] = "Cargo";
		d["Ping"] = "Ping";
		d["State"] = "Estado";
		d["Playtime"] = "Tempo jogado";
		d["Steam ID"] = "Steam ID";
		d["Player"] = "Jogador";
		d["Players on the server now"] = "Jogadores no servidor agora";
		d["Nobody is online"] = "Ninguém está online";
		d["Nobody left lately"] = "Ninguém saiu recentemente";
		d["Open profile"] = "Abrir perfil";
		d["Back to the players"] = "Voltar aos jogadores";
		d["Copy name"] = "Copiar nome";
		d["Copy Steam ID"] = "Copiar Steam ID";
		d["Kick"] = "Expulsar";
		d["Ban"] = "Banir";
		d["Gag"] = "Silenciar voz";
		d["Warn"] = "Advertir";
		d["Ban permanently"] = "Banir permanentemente";
		d["Reason"] = "Motivo";
		d["Recent reasons"] = "Motivos recentes";
		d["Add note"] = "Adicionar nota";
		d["Notes"] = "Notas";
		d["Warnings"] = "Advertências";
		d["History"] = "Histórico";
		d["Moderation"] = "Moderação";
	}

	static void PlayersProfile( Dictionary<string, string> d )
	{
		d["Connection"] = "Conexão";
		d["First seen"] = "Primeira vez visto";
		d["Last seen"] = "Visto por último";
		d["Sessions"] = "Sessões";
		d["Earlier names"] = "Nomes anteriores";
		d["Linked accounts"] = "Contas vinculadas";
		d["Ban-evasion score"] = "Índice de evasão de ban";
		d["Anticheat flags"] = "Alertas do anticheat";
		d["In force"] = "Em vigor";
		d["Expired"] = "Expirado";
		d["Lifted"] = "Removido";
		d["Never seen here"] = "Nunca visto aqui";
		d["No actions"] = "Sem ações";
		d["No ban or gag in force."] = "Nenhum banimento ou silenciamento ativo.";
		d["No flags."] = "Sem alertas.";
		d["No linked accounts."] = "Nenhuma conta vinculada.";
		d["No notes."] = "Sem notas.";
		d["Nothing on record."] = "Nada registrado.";
		d["You can't act on this player"] = "Você não pode agir sobre este jogador";
		d["Loading player"] = "Carregando jogador";
		d["Unknown player"] = "Jogador desconhecido";
	}

	static void Bans( Dictionary<string, string> d )
	{
		d["Bans and gags"] = "Banimentos e silenciamentos";
		d["Gags"] = "Silenciamentos";
		d["All"] = "Todos";
		d["Kind"] = "Tipo";
		d["By"] = "Por";
		d["When"] = "Quando";
		d["Length"] = "Duração";
		d["Time left"] = "Tempo restante";
		d["Permanent"] = "Permanente";
		d["Never ends"] = "Sem expiração";
		d["Lift"] = "Revogar";
		d["Lift ban"] = "Desbanir";
		d["Ungag"] = "Remover silenciamento";
		d["Lifting…"] = "Revogando…";
		d["Reason (optional)"] = "Motivo (opcional)";
		d["Open player"] = "Abrir jogador";
		d["Show in logs"] = "Ver nos registros";
		d["Search name, Steam ID, reason or issuer"] = "Buscar por nome, Steam ID, motivo ou autor";
		d["No bans or gags match."] = "Nenhum banimento ou silenciamento encontrado.";
		d["No one is banned or gagged."] = "Ninguém está banido ou silenciado.";
		d["You can't see bans or gags."] = "Você não tem permissão para ver banimentos ou silenciamentos.";
	}

	static void Commands( Dictionary<string, string> d )
	{
		d["Type a command"] = "Digite um comando";
		d["Type a command; Enter runs it"] = "Digite um comando; Enter executa";
		d["Tab completes   Enter runs   Esc closes"] = "Tab completa   Enter executa   Esc fecha";
		d["Search commands"] = "Buscar comandos";
		d["Pick a command on the left."] = "Escolha um comando à esquerda.";
		d["No command matches."] = "Nenhum comando corresponde.";
		d["No commands you can run."] = "Nenhum comando disponível para você.";
		d["No command starts like that."] = "Nenhum comando começa assim.";
		d["Command bar key"] = "Tecla da barra de comandos";
		d["Optional"] = "Opcional";
		d["For good"] = "Para sempre";
		d["Any text"] = "Qualquer texto";
		d["A number"] = "Um número";
		d["A whole number"] = "Um número inteiro";
		d["Name or Steam ID"] = "Nome ou Steam ID";
		d["Running…"] = "Executando…";
		d["Done."] = "Concluído.";
		d["Undone."] = "Desfeito.";
		d["It didn't work."] = "Não funcionou.";
	}

	static void Settings( Dictionary<string, string> d )
	{
		d["Menu"] = "Menu";
		d["Yours alone: kept on this machine."] = "Apenas suas: salvas neste computador.";
		d["Menu key"] = "Tecla do menu";
		d["Tap it to open or close the menu. Function keys belong to the game."] = "Toque para abrir ou fechar o menu. As teclas F1–F12 pertencem ao jogo.";
		d["Hold the key to peek"] = "Segurar tecla para espiar";
		d["Holding the menu key opens the menu until you let go."] = "Segurar a tecla do menu o mantém aberto até você soltar.";
		d["Freeze movement while open"] = "Travar movimento enquanto aberto";
		d["Off: you can still walk with the menu open."] = "Desativado: você ainda pode andar com o menu aberto.";
		d["Reduce motion"] = "Reduzir animações";
		d["Fades instead of movement; no glows or counting."] = "Transições suaves sem deslocamento, brilho ou contagem animada.";
		d["Search settings"] = "Buscar configurações";
		d["Language"] = "Idioma";
		d["Default language"] = "Idioma padrão";
		d["Menu language for admins who have not picked their own."] = "Idioma do menu para administradores que não escolheram o próprio.";
		d["Audit"] = "Auditoria";
		d["Days of audit log kept"] = "Dias de retenção da auditoria";
		d["Ban evasion"] = "Evasão de banimento";
		d["Days identities are kept"] = "Dias de retenção de identidades";
		d["Alert staff from score"] = "Alertar equipe a partir da pontuação";
		d["Kick from score"] = "Expulsar a partir da pontuação";
		d["Join alerts"] = "Alertas de entrada";
		d["Alert staff about returning offenders"] = "Alertar equipe sobre infratores reincidentes";
		d["Look back days"] = "Dias de retrospectiva";
		d["How to appeal a ban"] = "Como recorrer de um banimento";
	}

	static void Ranks( Dictionary<string, string> d )
	{
		d["New rank"] = "Novo cargo";
		d["Create rank"] = "Criar cargo";
		d["Delete rank"] = "Excluir cargo";
		d["Give rank"] = "Atribuir cargo";
		d["Change rank"] = "Alterar cargo";
		d["Remove from rank"] = "Remover do cargo";
		d["Immunity"] = "Imunidade";
		d["Inherits"] = "Herda";
		d["Inherit a rank"] = "Herdar um cargo";
		d["Members"] = "Membros";
		d["Permissions"] = "Permissões";
		d["Limits"] = "Limites";
		d["Direct"] = "Diretas";
		d["Check access"] = "Verificar acesso";
		d["Allow"] = "Permitir";
		d["Allowed"] = "Permitido";
		d["Deny"] = "Negar";
		d["Denied"] = "Negado";
		d["Granted"] = "Concedida";
		d["Not granted"] = "Não concedida";
		d["No limit"] = "Sem limite";
		d["Longest ban"] = "Banimento máximo";
		d["Longest gag"] = "Silenciamento máximo";
		d["Search members"] = "Buscar membros";
		d["Search permissions"] = "Buscar permissões";
	}

	static void Logs( Dictionary<string, string> d )
	{
		d["Audit log"] = "Registro de auditoria";
		d["Connections"] = "Conexões";
		d["Kills"] = "Abates";
		d["Spawns"] = "Spawns";
		d["Tools"] = "Ferramentas";
		d["Actor"] = "Autor";
		d["Target"] = "Alvo";
		d["Command"] = "Comando";
		d["Outcome"] = "Resultado";
		d["Details"] = "Detalhes";
		d["Range"] = "Período";
		d["Time (UTC)"] = "Hora (UTC)";
		d["Any command"] = "Qualquer comando";
		d["Any outcome"] = "Qualquer resultado";
		d["Last 24 hours"] = "Últimas 24 horas";
		d["Last 7 days"] = "Últimos 7 dias";
		d["Last 30 days"] = "Últimos 30 dias";
		d["Everything kept"] = "Todo o histórico";
		d["Success"] = "Sucesso";
		d["Failed"] = "Falhou";
		d["Refused"] = "Recusado";
		d["No change"] = "Sem alterações";
		d["Retention and export"] = "Retenção e exportação";
	}

	static void Modules( Dictionary<string, string> d )
	{
		d["Module"] = "Módulo";
		d["Source"] = "Origem";
		d["Version"] = "Versão";
		d["Author"] = "Autor";
		d["Added"] = "Adiciona";
		d["Bundled"] = "Integrado";
		d["Workshop"] = "Oficina";
		d["Running"] = "Em execução";
		d["On"] = "Ativo";
		d["Off"] = "Inativo";
		d["Not installed"] = "Não instalado";
		d["Needs"] = "Requer";
		d["Needed by"] = "Necessário para";
		d["Documentation"] = "Documentação";
		d["Read its guide"] = "Ler guia";
		d["Back to all modules"] = "Voltar a todos os módulos";
		d["Search modules"] = "Buscar módulos";
		d["No modules are installed"] = "Nenhum módulo instalado";
	}

	static void CAnticheat( Dictionary<string, string> d )
	{
		d["Check"] = "Verificação";
		d["Flags 24h"] = "Alertas 24h";
		d["Last flag"] = "Último alerta";
		d["Recent flags"] = "Alertas recentes";
		d["No flags yet"] = "Nenhum alerta ainda";
		d["Evidence"] = "Evidências";
		d["Options"] = "Opções";
		d["CAnticheat options"] = "Opções do CAnticheat";
		d["Sensitivity"] = "Sensibilidade";
		d["Lenient"] = "Branda";
		d["Standard"] = "Padrão";
		d["Strict"] = "Rigorosa";
		d["Custom"] = "Personalizada";
		d["Action"] = "Ação";
		d["Strikes"] = "Infrações";
		d["Dry run"] = "Modo simulação";
		d["Silent"] = "Silencioso";
		d["Alerts"] = "Alertas";
		d["Advanced"] = "Avançado";
		d["Screenshots"] = "Capturas de tela";
		d["Open screenshot"] = "Abrir captura";
		d["Export and import"] = "Exportar e importar";
		d["Last 30 seconds"] = "Últimos 30 segundos";
		d["Every check rests (CAnticheat off)."] = "Todas as verificações estão pausadas (CAnticheat desativado).";
	}

	static void CAnticheatChecks( Dictionary<string, string> d )
	{
		d["Aimbot"] = "Aimbot";
		d["pSilent"] = "pSilent";
		d["Silent aim"] = "Silent aim";
		d["Triggerbot"] = "Triggerbot";
		d["ESP / wallhack"] = "ESP / wallhack";
		d["Ammo"] = "Munição";
		d["Impossible angles"] = "Ângulos impossíveis";
		d["Bait player"] = "Jogador isca";
		d["Floods"] = "Flood de requisições";
		d["Heartbeat"] = "Sinal de vida";
		d["Honeypots"] = "Armadilhas";
		d["Join floods"] = "Flood de conexões";
		d["Lag blame"] = "Culpado por lag";
		d["Names"] = "Nomes";
		d["Shot validation"] = "Validação de disparos";
		d["No spread"] = "Sem dispersão";
		d["Visual tampering"] = "Adulteração visual";
		d["Air jump"] = "Pulo no ar";
		d["Cameras"] = "Câmeras";
		d["Prop driving"] = "Condução de props";
		d["Fake lag"] = "Fake lag";
		d["Fly and noclip"] = "Voo e noclip";
		d["Physgun and carry"] = "Physgun e transporte";
		d["Ownership"] = "Propriedade";
		d["Prop kills"] = "Prop kill";
		d["Spawn and dupe guard"] = "Proteção de spawn e dupes";
		d["Speed"] = "Velocidade";
		d["Prop surf"] = "Prop surf";
		d["Teleport"] = "Teleporte";
		d["Throw speed"] = "Velocidade de arremesso";
		d["Out of world"] = "Fora do mapa";
	}

	static void PrefixesAndMaps( Dictionary<string, string> d )
	{
		d["New prefix"] = "Novo prefixo";
		d["No prefix"] = "Sem prefixo";
		d["Tag"] = "Tag";
		d["Tag effect"] = "Efeito da tag";
		d["Name effect"] = "Efeito do nome";
		d["Effects"] = "Efeitos";
		d["Presets"] = "Predefinições";
		d["Preview as"] = "Visualizar como";
		d["Custom code"] = "Código personalizado";
		d["Edit the code"] = "Editar código";
		d["Body tag"] = "Tag corporal";
		d["Display"] = "Exibição";
		d["Playing now"] = "Em execução";
		d["Change map"] = "Trocar mapa";
		d["Change the map?"] = "Trocar o mapa?";
		d["Restart"] = "Reiniciar";
		d["Restart the map?"] = "Reiniciar o mapa?";
		d["Browse"] = "Explorar";
		d["Favourites"] = "Favoritos";
		d["Recent"] = "Recentes";
		d["Popular"] = "Populares";
		d["Trending"] = "Em alta";
		d["Newest"] = "Mais recentes";
		d["Search sbox.game's maps"] = "Buscar mapas no sbox.game";
	}

	static void Common( Dictionary<string, string> d )
	{
		d["Loading"] = "Carregando";
		d["Loading…"] = "Carregando…";
		d["Saving"] = "Salvando";
		d["Saved"] = "Salvo";
		d["Working…"] = "Processando…";
		d["Asking the server"] = "Consultando o servidor";
		d["None"] = "Nenhum";
		d["Nothing"] = "Nada";
		d["Nothing matches"] = "Nenhum resultado correspondente";
		d["Nothing here yet"] = "Nada por aqui ainda";
		d["No results"] = "Sem resultados";
		d["No players found"] = "Nenhum jogador encontrado";
		d["Previous page"] = "Página anterior";
		d["Next page"] = "Próxima página";
		d["Type to filter"] = "Digite para filtrar";
		d["Warning"] = "Aviso";
		d["VANISHED"] = "INVISÍVEL";
		d["Press a key"] = "Pressione uma tecla";
		d["Language set to {0}."] = "Idioma definido para {0}.";
		d["Language reset to server default ({0})."] = "Idioma redefinido para o padrão do servidor ({0}).";
		d["Current language: {0} ({1}). Supported: {2}."] = "Idioma atual: {0} ({1}). Suportados: {2}.";
		d["{0} of {1}"] = "{0} de {1}";
	}
}
