# MyStreamBot

Bot para lives integrado ao AxelChat via WebSocket.

## Pontos por mensagem

A regra atual de recompensa é:

- Mensagem válida diferente da mensagem anterior do mesmo usuário: **+10 pontos e +10 XP**.
- Mensagem igual à mensagem anterior consecutiva: **0 pontos**.
- A comparação ignora maiúsculas/minúsculas e espaços extras.
- A comparação **não remove acentos**.
- A comparação é feita por usuário + plataforma.
- Se o usuário enviar A, B, A, as três mensagens podem receber pontos.
- Mensagens vazias ou marcadas como deletadas não recebem pontos.

Cada recompensa gera uma `PointTransaction` do tipo `MessageReward`.

## Histórico local de testes

O Worker grava um histórico em JSON Lines (`.jsonl`) no diretório:

```text
Logs/
```

O arquivo é criado por dia:

```text
Logs/axelchat-YYYY-MM-DD.jsonl
```

O histórico inclui:

- mensagens recebidas;
- usuário, plataforma e UserId;
- avatar;
- texto da mensagem;
- MessageId;
- resultado da recompensa (`REWARDED` ou `IGNORED`);
- pontos concedidos;
- saldo após a recompensa;
- motivo da decisão;
- JSON original recebido do AxelChat;
- eventos brutos do AxelChat;
- início, encerramento e erros do Worker.

Esses arquivos podem ser enviados posteriormente para análise dos testes em live.

## Deduplicação persistente de mensagens

O Worker não depende mais apenas de memória para evitar recompensas duplicadas.

- `MessageId` do AxelChat é usado como identidade principal do evento.
- Quando não existe `MessageId`, é usado `Platform + UserId + PublishedAt + mensagem normalizada`.
- Se também não houver `PublishedAt`, é usado um hash do payload.
- A chave fica em `PointTransactions.SourceMessageKey` com índice único no SQLite.
- `StreamerUser.LastChatMessageNormalized` é persistido para manter a regra de mensagens consecutivas após reiniciar o Worker.
- O `Program.cs` atualiza automaticamente bancos existentes adicionando as novas colunas e o índice.

Portanto, reiniciar o Worker ou reconectar ao AxelChat não deve conceder novamente pontos por um evento já processado.

---

## 🎭 Biblioteca de Memes — SofaPlayersGameplay

Use o comando `!meme ID` no chat para reproduzir um meme. Cada reprodução custa **20 pontos**.

| Imagem | Meme | ID | Comando |
|---|---|---:|---|
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/achou%20errado%20otario_img.jpg" width="120" alt="achou errado otario"> | achou errado otario | **1** | `!meme 1` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Agora%20eu%20entendi_img.jpg" width="120" alt="Agora eu entendi"> | Agora eu entendi | **2** | `!meme 2` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Chaves%20-%20da%20zero%20pra%20ele_img.jpg" width="120" alt="Chaves - da zero pra ele"> | Chaves - da zero pra ele | **3** | `!meme 3` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Chaves%20com%20medo_img.jpg" width="120" alt="Chaves com medo"> | Chaves com medo | **4** | `!meme 4` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Chega!_img.jpg" width="120" alt="Chega!"> | Chega! | **5** | `!meme 5` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/creditos%20finais_img.jpg" width="120" alt="creditos finais"> | creditos finais | **6** | `!meme 6` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Da%20at%C3%A9%20um%20arrepio_img.jpg" width="120" alt="Da até um arrepio"> | Da até um arrepio | **7** | `!meme 7` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/dan%C3%A7ando%20no%20velorio_img.jpg" width="120" alt="dançando no velorio"> | dançando no velorio | **8** | `!meme 8` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/e%20memo%20fodase_img.jpg" width="120" alt="e memo fodase"> | e memo fodase | **9** | `!meme 9` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Estou%20sentindo%20uma%20treta!_img.jpg" width="120" alt="Estou sentindo uma treta!"> | Estou sentindo uma treta! | **10** | `!meme 10` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Eu%20nao%20assumo%20este%20bo_img.jpg" width="120" alt="Eu nao assumo este bo"> | Eu nao assumo este bo | **11** | `!meme 11` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Eu%20nao%20entendi%20foi%20nada_img.jpg" width="120" alt="Eu nao entendi foi nada"> | Eu nao entendi foi nada | **12** | `!meme 12` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Eu%20nao%20estou%20suportando%20mais_img.jpg" width="120" alt="Eu nao estou suportando mais"> | Eu nao estou suportando mais | **13** | `!meme 13` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Eu%20sou%20ladrao_img.jpg" width="120" alt="Eu sou ladrao"> | Eu sou ladrao | **14** | `!meme 14` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/eu%20sou%20louco_img.jpg" width="120" alt="eu sou louco"> | eu sou louco | **15** | `!meme 15` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Eu%20sou%20rica_img.jpg" width="120" alt="Eu sou rica"> | Eu sou rica | **16** | `!meme 16` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/eu%20sou%20um%20merda%20mermao_img.jpg" width="120" alt="eu sou um merda mermao"> | eu sou um merda mermao | **17** | `!meme 17` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Eu%20tenho%20probleminha_img.jpg" width="120" alt="Eu tenho probleminha"> | Eu tenho probleminha | **18** | `!meme 18` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Ficou%20%C3%B3%2C%20uma%20bosta_img.jpg" width="120" alt="Ficou ó, uma bosta"> | Ficou ó, uma bosta | **19** | `!meme 19` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Foi%20otimo_img.jpg" width="120" alt="Foi otimo"> | Foi otimo | **20** | `!meme 20` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Fudeu%20de%20vez_img.jpg" width="120" alt="Fudeu de vez"> | Fudeu de vez | **21** | `!meme 21` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Gloria%20a%20deuxx_img.jpg" width="120" alt="Gloria a deuxx"> | Gloria a deuxx | **22** | `!meme 22` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Goku%20-%20mas%20que%20porra%20%C3%A9%20essa_img.jpg" width="120" alt="Goku - mas que porra é essa"> | Goku - mas que porra é essa | **23** | `!meme 23` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/heheee_img.jpg" width="120" alt="heheee"> | heheee | **24** | `!meme 24` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/isso%20daqui%20da%20uma%20cadeia_img.jpg" width="120" alt="isso daqui da uma cadeia"> | isso daqui da uma cadeia | **25** | `!meme 25` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Isso%20s%C3%B3%20por%20que%20eu%20estava%20testando%20ele_img.jpg" width="120" alt="Isso só por que eu estava testando ele"> | Isso só por que eu estava testando ele | **26** | `!meme 26` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Kiko%20cale-se_img.jpg" width="120" alt="Kiko cale-se"> | Kiko cale-se | **27** | `!meme 27` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/mano%2C%20voce%20tem%20demencia_img.jpg" width="120" alt="mano, voce tem demencia"> | mano, voce tem demencia | **28** | `!meme 28` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/mas%20%C3%A9%20burro!_img.jpg" width="120" alt="mas é burro!"> | mas é burro! | **29** | `!meme 29` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/meeeu%20deeeus_img.jpg" width="120" alt="meeeu deeeus"> | meeeu deeeus | **30** | `!meme 30` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/o%20cora%C3%A7%C3%A3o%20chegou%20a%20bater_img.jpg" width="120" alt="o coração chegou a bater"> | o coração chegou a bater | **31** | `!meme 31` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/o%20maluco%20%C3%A9%20brabo_img.jpg" width="120" alt="o maluco é brabo"> | o maluco é brabo | **32** | `!meme 32` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/obrigado%20amigo%2C%20voce%20%C3%A9%20um%20amigo_img.jpg" width="120" alt="obrigado amigo, voce é um amigo"> | obrigado amigo, voce é um amigo | **33** | `!meme 33` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/oh%20shit%2C%20here%20go%20again_img.jpg" width="120" alt="oh shit, here go again"> | oh shit, here go again | **34** | `!meme 34` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Ou%20sera%20que%20nao_img.jpg" width="120" alt="Ou sera que nao"> | Ou sera que nao | **35** | `!meme 35` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/que%20demais!%20ain%20que%20delicia!_img.jpg" width="120" alt="que demais! ain que delicia!"> | que demais! ain que delicia! | **36** | `!meme 36` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Que%20deselegante_img.jpg" width="120" alt="Que deselegante"> | Que deselegante | **37** | `!meme 37` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Que%20nojo_img.jpg" width="120" alt="Que nojo"> | Que nojo | **38** | `!meme 38` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Tiringa%20Apaga%20essa%20peste%20ai_img.jpg" width="120" alt="Tiringa Apaga essa peste ai"> | Tiringa Apaga essa peste ai | **39** | `!meme 39` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Tudo%20errado_img.jpg" width="120" alt="Tudo errado"> | Tudo errado | **40** | `!meme 40` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/uma%20hora%20depois_img.jpg" width="120" alt="uma hora depois"> | uma hora depois | **41** | `!meme 41` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/vai%20filhao_img.jpg" width="120" alt="vai filhao"> | vai filhao | **42** | `!meme 42` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/%C3%89%20claro_img.jpg" width="120" alt="É claro"> | É claro | **43** | `!meme 43` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/%C3%A9%20essa%20pe%C3%A7a%20que%20voce%20queria_img.jpg" width="120" alt="é essa peça que voce queria"> | é essa peça que voce queria | **44** | `!meme 44` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/%C3%A9%20impresionante%20o%20grau%20de%20maldade%20que%20voc%C3%AAs%20tem_img.jpg" width="120" alt="é impresionante o grau de maldade que vocês tem"> | é impresionante o grau de maldade que vocês tem | **45** | `!meme 45` |

### Novos memes adicionados (IDs 46–63)

| Imagem | Meme | ID | Comando |
|---|---|---:|---|
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/aham%20sei_img.jpg" width="120" alt="aham sei"> | aham sei | **46** | `!meme 46` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/as%20vezes%20nao_img.jpg" width="120" alt="as vezes nao"> | as vezes nao | **47** | `!meme 47` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/bichao%20mesmo_img.jpg" width="120" alt="bichao mesmo"> | bichao mesmo | **48** | `!meme 48` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/bicho%20vindo_img.jpg" width="120" alt="bicho vindo"> | bicho vindo | **49** | `!meme 49` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/complicou_img.jpg" width="120" alt="complicou"> | complicou | **50** | `!meme 50` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/e%20mesmo%20e_img.jpg" width="120" alt="e mesmo e"> | e mesmo e | **51** | `!meme 51` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/e%20realmente_img.jpg" width="120" alt="e realmente"> | e realmente | **52** | `!meme 52` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/e%20ta%20bom_img.jpg" width="120" alt="e ta bom"> | e ta bom | **53** | `!meme 53` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/e%20verdade_img.jpg" width="120" alt="e verdade"> | e verdade | **54** | `!meme 54` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/empolgante_img.jpg" width="120" alt="empolgante"> | empolgante | **55** | `!meme 55` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/ih%20rapaz_img.jpg" width="120" alt="ih rapaz"> | ih rapaz | **56** | `!meme 56` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/mentira_img.jpg" width="120" alt="mentira"> | mentira | **57** | `!meme 57` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/nao%20consegue%20ne_img.jpg" width="120" alt="nao consegue ne"> | nao consegue ne | **58** | `!meme 58` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/nao%20sei_img.jpg" width="120" alt="nao sei"> | nao sei | **59** | `!meme 59` |
| — | nossa | **60** | `!meme 60` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/sofaplayers_img.png" width="120" alt="sofaplayers"> | sofaplayers | **61** | `!meme 61` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/ta%20fudido_img.jpg" width="120" alt="ta fudido"> | ta fudido | **62** | `!meme 62` |
| <img src="https://raw.githubusercontent.com/gustavoglu/MyStreamBot/develop/memes/Wuchang_img.png" width="120" alt="Wuchang"> | Wuchang | **63** | `!meme 63` |

### Redes sociais

- YouTube: https://www.youtube.com/@SofaPlayersGameplay
- TikTok: https://www.tiktok.com/@sofa.players
- Instagram: https://www.instagram.com/sofaplayers/
