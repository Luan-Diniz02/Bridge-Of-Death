# 🌉 Bridge of Death: Sobreviva ou Morra Tentando

[![Versão](https://img.shields.io/badge/Vers%C3%A3o-2.0-purple.svg)]()
[![Unity](https://img.shields.io/badge/Unity-6000.3.25f1-lightgrey.svg)](https://unity.com/)
[![C#](https://img.shields.io/badge/C%23-Programming-blue.svg)](https://docs.microsoft.com/en-us/dotnet/csharp/)
[![URP](https://img.shields.io/badge/Render%20Pipeline-URP-orange.svg)](https://unity.com/srp/universal-render-pipeline)
[![Plataforma](https://img.shields.io/badge/Plataforma-Windows%20%7C%20Linux-green.svg)]()

> **[Clique aqui para ver a apresentação visual do projeto (Gamma)](https://gamma.app/docs/Bridge-of-Death-Sobreviva-ou-Morra-Tentando-8j71j6iu8nrmypj)**

<p align="center">
  <img src="docs/gif/gameplay.gif" alt="Gameplay de Bridge of Death" width="760" />
</p>

## 📖 Sobre o Projeto
**Bridge of Death** é um jogo 3D de sobrevivência e percurso (*runner* em 3 faixas) para desktop (Windows e Linux), com suporte a **Single Player** e **Multijogador Local (Split-Screen Vertical)**. O jogador é desafiado a atravessar a tensa **Ponte São Félix** até a **Nova Marabá**, sobrevivendo a um surto viral no ano de 2026 ao longo de um trajeto de **2,1 km**. O foco central é a gestão de recursos, reflexos rápidos para desvio de obstáculos e sobrevivência progressiva.

## ✨ Novidades da Versão 2.0
* **Multijogador Local Split-Screen Vertical (Competitivo):** 2 jogadores disputam lado a lado nos dois sentidos da Ponte São Félix, com spawns independentes, HUD própria (vida, moedas e barras de power-ups), seleção individual de personagem para o Jogador 2 e tela comparativa de resultado com destaque de vencedor.
* **Cena Unificada (`Game.unity`) com Menu Integrado na Ponte:** transição cinematográfica de câmera (Cinemachine 3) direto do menu inicial para a corrida sem tela de carregamento, preview 3D ao vivo ao trocar de personagem na Loja e **contagem regressiva (`3, 2, 1, GO!`)** antes da largada.
* **Controles Simultâneos:** suporte nativo a teclado compartilhado (`WASD` + Setas) e Gamepads sem conflito de dispositivos.
* **Polimento Visual, Animações e Arquitetura:** reforço de contraste nos menus (`ContrastBackdrop`), transição suave de dano (`Hit → Running`) nos 4 personagens e organização modular da cena com *Prefab Variants*.

## 🎮 Jogabilidade e Mecânicas
O objetivo principal é alcançar o final do percurso gerenciando vida, power-ups e velocidade crescente.

* **Modos de Jogo:**
  * **Single Player:** Corrida individual pela ponte buscando completar o trajeto e acumular moedas para a Loja.
  * **Multijogador Local (Split-Screen Competitivo):** Dois jogadores disputam simultaneamente em tela dividida verticalmente, cada um em um sentido paralelo da ponte com spawns aleatórios e independentes, HUD própria (vida, moedas e barras de power-ups) e seleção individual de personagem para o Jogador 2. Vence quem cruzar a linha de chegada primeiro; se um jogador for eliminado, o outro continua correndo, e caso ambos morram, vence quem percorreu a maior distância (desempate por pontuação).
* **Movimentação em 3 Faixas e Aceleração Progressiva:** O personagem corre continuamente pela ponte com aumento gradual de velocidade ao longo do tempo, alternando entre 3 faixas, pulando e deslizando.
* **Inimigos e Obstáculos:**
  * **Zumbis:** Inimigos que alternam de faixa de forma aleatória, pulam obstáculos e causam dano por contato.
  * **Barricadas:** Obstáculos estáticos na pista que exigem desvio rápido para evitar perda de vida.
* **Sistema de Coletáveis e Power-ups:**
  * **Moedas:** Acumuláveis durante a corrida e persistidas para desbloquear novos personagens na Loja.
  * **Coração (Heal):** Restaura pontos de vida perdidos (até o limite máximo).
  * **Escudo de Invencibilidade (Shield):** Protege temporariamente contra dano, permitindo atravessar barricadas e atropelar zumbis com *knockback* (contabilizando abates).
  * **Speed-up (Speed Boost):** Aumenta temporariamente a velocidade de corrida, exibindo uma barra regressiva na HUD.
* **Pontuação e Economia Persistente:** Ao concluir a fase ou morrer, o jogo calcula a recompensa total em moedas somando moedas coletadas, bônus por vidas restantes (`+5` por vida) e bônus por zumbis derrotados (`+10` por abate), salvando o progresso via `PlayerPrefs`.
* **Personagens Jogáveis:** Três sobreviventes inspirados na própria equipe com atributos distintos: **Luan (Diniz)** *(personagem inicial)*, **Frank** e **Saulo** *(desbloqueáveis na Loja, com preview 3D ao vivo na ponte)*.

## 📸 Capturas de Tela

| Menu Inicial | Modo Multijogador (Split-Screen Vertical) |
| :---: | :---: |
| <img src="docs/screenshots/menu-bridge.jpg" alt="Menu Inicial na Ponte" width="420" /> | <img src="docs/screenshots/multiplayer-splitscreen.jpg" alt="Gameplay Split-Screen Vertical" width="420" /> |

| Loja de Personagens | Configurações de Vídeo e Áudio |
| :---: | :---: |
| <img src="docs/screenshots/menu-store.jpg" alt="Loja de Personagens" width="420" /> | <img src="docs/screenshots/settings.jpg" alt="Tela de Configurações" width="420" /> |

<p align="center">
  <img src="docs/screenshots/level-completed.png" alt="Tela de Fim de Partida e Estatísticas" width="540" /><br/>
  <sub><em>Tela de Fim de Partida com estatísticas e cálculo de bônus de moedas</em></sub>
</p>

## ⌨️ Controles

| Ação | Jogador 1 | Jogador 2 (Split-Screen) |
| :--- | :--- | :--- |
| **Mover para a esquerda** | `A` ou Gamepad 1 (`Stick` / `D-Pad`) | `←` ou Gamepad 2 (`Stick` / `D-Pad`) |
| **Mover para a direita** | `D` ou Gamepad 1 (`Stick` / `D-Pad`) | `→` ou Gamepad 2 (`Stick` / `D-Pad`) |
| **Pular** | `W` ou Gamepad 1 (`↑`) | `↑` ou Gamepad 2 (`↑`) |
| **Deslizar** | `S` ou Gamepad 1 (`↓`) | `↓` ou Gamepad 2 (`↓`) |

> *Nota: Ambos os jogadores podem jogar simultaneamente no mesmo teclado (`WASD` + Setas). Caso apenas 1 Gamepad esteja conectado, o Jogador 2 pode utilizá-lo automaticamente junto das setas direcionais.*

## 🛠️ Arquitetura Técnica e Tecnologias
Este projeto foi desenvolvido do zero na **Unity (`6000.3.25f1`)** utilizando **C#**, aplicando princípios **SOLID** e padrão de *Managers* para manter o código modular e extensível.

### 📦 Stack e Recursos da Engine
* **Universal Render Pipeline (URP 17.3.0):** Renderização 3D otimizada com pós-processamento e materiais customizados.
* **Unity Input System (`1.20.0`):** Leitura de controles via *Input Actions* (`Player_Input.inputactions`), com instâncias isoladas por jogador em Split-Screen para permitir uso simultâneo do mesmo teclado e Gamepads sem conflito.
* **Cinemachine (`3.1.4`):** Controle suave de câmera em terceira pessoa, câmera de morte (`ActivateDeathCamera`) e suporte a Split-Screen Vertical com `OutputChannels` (`Channel01` e `Channel02`) independentes.
* **TextMeshPro & UGUI:** Menus responsivos, loja de personagens, HUD de vida, moedas, distância percorrida (`DistanceView`), barras temporizadoras de power-ups (`BarManager`) e tela de estatísticas.
* **AudioMixer (`MainAudioMixer.mixer`):** Controle independente de volume para efeitos sonoros e trilha sonora, alternando automaticamente entre música do Menu e do *Gameplay* e silenciando efeitos sonoros em pausas/menus.

### 🧠 Integração com IA e Ferramentas Externas
* **Modelagem 3D Original:** Para garantir identidade visual própria, os personagens foram gerados com auxílio de Inteligência Artificial utilizando **Meshy AI** e **Tripo 3D**.
* **Animações Dinâmicas:** Uso do **Mixamo** para 6 animações base (*Idle, Run, Jump, Slide, Hit/Damage, Death*), orquestradas por *Animator Controllers* com parâmetros de transição (`float`/`trigger`/`bool`).
* **Materiais e Cenários:** Texturas realistas para asfalto, concreto, metal e água integradas via Unity Asset Store e configuradas nos *Materials* do cenário da ponte.

### ⚙️ Lógica e Scripts Principais (`Assets/Scripts/`)
* **Jogabilidade e Entidades:**
  * `PlayerController.cs`, `LaneController.cs` e `PlayerManager.cs`: Movimentação em faixas com centro configurável por pista (`SetCenterLaneX`), pulo, aceleração progressiva, vida/estatísticas individuais por jogador, corrotinas de power-ups, *spawn* dos personagens selecionados e pareamento de input para 1 ou 2 jogadores.
  * `EnemyController.cs` e `ObstacleController.cs`: IA de troca aleatória de faixas restrita à própria pista, salto sobre obstáculos, detecção direta por `PlayerController`, *knockback* ao ser derrotado com escudo e contabilização individual de abates.
  * `SpawnManager.cs`: Geração procedural periódica e independente por pista, configurando automaticamente o centro de faixa dos inimigos spawnados.
  * `Collectibles.cs`: Interação otimizada por gatilhos (`OnTriggerEnter` via `TryGetComponent<PlayerController>`), creditando moedas e aplicando cura, escudo e velocidade diretamente no jogador que coletou.
* **Câmera, UI e Fluxo da Partida:**
  * `GameFlowManager.cs`: Orquestração da cena unificada (`Assets/Scenes/Game.unity`) no fluxo `Menu → Contagem Regressiva (3, 2, 1, GO!) → Playing` com preview 3D ao vivo na ponte e *blend* suave de câmera Cinemachine.
  * `CameraManager.cs` e `CameraController.cs`: Vinculação automática das câmeras Cinemachine para Menu, Single Player ou Split-Screen Vertical (viewports `0..0.5` e `0.5..1` com `Channel01`/`Channel02` e desativação do `AudioListener` duplicado).
  * `UIManager.cs`, `BarManager.cs`, `CoinManager.cs`, `HealthBarController.cs` e `DistanceView.cs`: Vinculação individual por jogador das barras de power-ups, corações de vida, moedas, distância percorrida e avisos de eliminação.
  * `LevelCompleted.cs`, `MultiplayerMatchManager.cs` e `FinishLineTrigger.cs`: Controle de fim de fase/Game Over (Single Player) e regras competitivas de chegada, eliminação, desempate por distância, destaque visual do vencedor e placar comparativo (Multiplayer).
* **Economia, Loja e Seleção de Modo:**
  * `CurrencyManager.cs`, `SimpleStoreManager.cs`, `SimpleStoreCharacter.cs`, `CharacterSelection.cs`, `PlayerSelectionMenu.cs` e `GameSettings.cs`: Saldo persistente, compra/seleção de personagens, reuso da loja para escolha do Jogador 2 (`ESCOLHER P2`) e transição sem *loading* na cena unificada `Game.unity`.
* **Menus e Configurações (`Assets/Scripts/Settings/`):**
  * `MenuManager.cs`, `ISettingsManager.cs`, `AudioSettingsManager.cs`, `VideoSettingsManager.cs` e `SettingsDataManager.cs`: Navegação entre menus (Jogar, Loja, Configurações, Créditos e Sair) e persistência de áudio, tela cheia, resolução dinâmica e contador de FPS.

## 🚀 Como Jogar
1. Acesse a aba **Releases** na lateral direita deste repositório.
2. Faça o *download* do arquivo compactado da versão jogável (`v2.0`) correspondente ao seu sistema operacional.
3. Extraia o conteúdo para uma pasta no seu computador.
4. Execute o binário do jogo:
   * **Windows:** Execute `Bridge-Of-Death.exe` (ou `BridgeOfDeath.exe`, conforme o pacote da release).
   * **Linux:** Dê permissão de execução (`chmod +x Bridge-Of-Death.x86_64`) e execute o binário.

## 💻 Como Executar no Editor (Desenvolvimento)
1. Clone este repositório:
   ```bash
   git clone https://github.com/Luan-Diniz02/Bridge-Of-Death.git
   ```
2. Abra o projeto pelo **Unity Hub** utilizando a versão **Unity `6000.3.25f1`** (ou compatível da linha 6000.3).
3. Abra a cena principal unificada em `Assets/Scenes/Game.unity` e pressione **Play**.

## 👥 Equipe de Desenvolvimento
Projeto desenvolvido como aplicação prática da disciplina de **Projetos em Engenharia** na **UNIFESSPA**.
* **Desenvolvedores:** Frank Fábio Santos da Silva, Luan Pereira Diniz e Saulo Gomes Martins.
* **Orientador:** Prof. Manoel Ribeiro Filho.
