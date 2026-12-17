# Bridge of Death: Sobreviva ou Morra Tentando

[![Versão](https://img.shields.io/badge/Vers%C3%A3o-3.0-purple.svg)]()
[![Unity](https://img.shields.io/badge/Unity-6000.3.25f1-lightgrey.svg)](https://unity.com/)
[![C#](https://img.shields.io/badge/C%23-Programming-blue.svg)](https://docs.microsoft.com/en-us/dotnet/csharp/)
[![URP](https://img.shields.io/badge/Render%20Pipeline-URP-orange.svg)](https://unity.com/srp/universal-render-pipeline)
[![Plataforma](https://img.shields.io/badge/Plataforma-Windows%20%7C%20Linux-green.svg)]()

> **[Clique aqui para ver a apresentação visual do projeto (Gamma)](https://gamma.app/docs/Bridge-of-Death-Sobreviva-ou-Morra-Tentando-8j71j6iu8nrmypj)**

<p align="center">
  <img src="docs/gif/gameplay.gif" alt="Gameplay de Bridge of Death" width="760" />
</p>

## Sobre o Projeto
**Bridge of Death** é um jogo 3D de sobrevivência no gênero **Infinite Runner** (em 3 faixas) para desktop (Windows e Linux), com suporte a **Single Player** e **Multijogador Local (Split-Screen Vertical)**. Ambientado na **Ponte São Félix** durante um surto viral em 2026, o jogo desafia os jogadores a percorrerem a maior distância possível sob clima e horário dinâmicos, desviando de barreiras, vigas suspensas, muros altos e hordas de zumbis em velocidade progressiva.

## Novidades da Versão 3.0 (Modo Infinite Run)
* **Corrida Infinita com Ponte Modular e Floating Origin:** geração contínua de segmentos da ponte (`BridgeChunk` e `BridgeChunk_Arch` a cada 3 segmentos) com reciclagem circular, acompanhamento de água/chuva e reposicionamento automático de coordenadas (`FloatingOriginManager`) para evitar imprecisão de ponto flutuante em grandes distâncias.
* **Sistema de Ondas e 4 Tipos de Obstáculos:** 15 padrões balanceados em `ObstaclePatternData` (com fileiras e arcos parabólicos de moedas, espaçamento dinâmico por velocidade e pré-spawn já durante a contagem `3, 2, 1, GO!`), combinando barricadas baixas puláveis, barreiras de concreto baixas, vigas suspensas para **Slide** e muros altos (`FullBlocker`).
* **Mecânica de Slide Real e Responsividade de Input:** redução física da hitbox do `CharacterController` durante o slide, *fast-fall* no ar, *Jump Buffer* (`0,15s`), *Coyote Time* (`0,08s`), troca de faixa imediata sem bloqueio, detecção por borda de subida por eixo e transições diretas `Slide <-> Jump` nos Animators.
* **IA Aprimorada dos Zumbis:** detecção antecipada de obstáculos altos (`7,5m` via `Physics.RaycastNonAlloc`) com escolha inteligente de faixa livre (`FindSafeLane`) e espera em `Idle` durante a contagem regressiva.
* **Ciclo Dinâmico de Clima, Horário e Horizonte:** 5 fases atmosféricas contínuas (Noite Chuvosa, Amanhecer, Dia Claro, Entardecer e Tempestade Nublada) com shader customizado de crossfade de Cubemap (`BridgeOfDeath/SkyboxBlendedCubemap`), neblina linear por clima, controle automático de chuva e acendimento dos postes da ponte.
* **Áudio Dinâmico (Pitch) e Recordes Persistentes:** variação de pitch em zumbis e obstáculos, escala progressiva por combo nas fileiras de moedas (independente por jogador), passos proporcionais à velocidade e feedback visual dourado ao superar o recorde no `DistanceView` (`HighScoreManager`).
* **Modo Multiplayer *Last Man Standing*:** quando um jogador é eliminado, o sobrevivente vence imediatamente se estiver à frente ou continua correndo para superar a distância do rival.
* **Refatoração Arquitetural, Performance e Higienização:** decomposição do `PlayerController` em componentes coesos (`PlayerMovement`, `PlayerHealth`, `PlayerPowerUps` e `PlayerInputHandler`), Object Pooling Zero-GC com pré-aquecimento, GPU Instancing, otimização das malhas de `Diniz3D` (-88%) e `Saulo3D` (-93,5%), suíte com **8 testes automatizados EditMode** e remoção de ~1,95 GB de assets legados/não utilizados.

## Jogabilidade e Mecânicas
O objetivo principal é sobreviver o máximo de metros possível gerenciando vida, power-ups, obstáculos variados e velocidade crescente (até o teto controlado `maxSpeed`).

* **Modos de Jogo:**
  * **Single Player:** Corrida infinita buscando superar o próprio recorde de distância (`HighScoreManager`) e acumular moedas para a Loja.
  * **Multijogador Local (Split-Screen Competitivo):** Dois jogadores disputam lado a lado em tela dividida verticalmente, cada um em um sentido paralelo da ponte com ondas independentes, HUD própria e seleção individual de personagem para o Jogador 2. Segue a regra *Last Man Standing* (vence quem alcançar a maior distância; desempate por pontuação).
* **Movimentação em 3 Faixas, Pulo e Slide:** Corrida contínua com aceleração progressiva, troca lateral instantânea entre 3 faixas, salto com *Jump Buffer* e *Coyote Time*, e *Slide* com redução de altura da hitbox e *fast-fall*.
* **Inimigos e Obstáculos:**
  * **Zumbis:** Inimigos que saltam barreiras baixas, detectam muros/vigas altas à frente e escolhem proativamente uma faixa livre para desviar.
  * **Obstáculos Variados:** Barricadas baixas e barreiras de concreto baixas (pular), vigas suspensas (deslizar por baixo) e muros altos (trocar de faixa).
* **Coletáveis e Power-ups:**
  * **Moedas:** Dispostas em fileiras longas e arcos sobre barreiras, com pitch crescente por sequência e persistência para a Loja.
  * **Coração (Heal):** Restaura pontos de vida perdidos (até o limite máximo do personagem).
  * **Escudo de Invencibilidade (Shield):** Protege temporariamente contra dano, permitindo atravessar obstáculos e atropelar zumbis com *knockback* (contabilizando abates).
  * **Speed-up (Speed Boost):** Aumenta temporariamente a velocidade de corrida com VFX dedicado e barra regressiva na HUD.
* **Personagens Jogáveis:** Sobreviventes inspirados na própria equipe com atributos distintos: **Luan (Diniz)** *(personagem inicial)*, **Frank** e **Saulo** *(desbloqueáveis na Loja, com preview 3D ao vivo na ponte)*.

## Capturas de Tela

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

## Controles

| Ação | Jogador 1 | Jogador 2 (Split-Screen) |
| :--- | :--- | :--- |
| **Mover para a esquerda** | `A` ou Gamepad 1 (`Stick` / `D-Pad`) | `←` ou Gamepad 2 (`Stick` / `D-Pad`) |
| **Mover para a direita** | `D` ou Gamepad 1 (`Stick` / `D-Pad`) | `→` ou Gamepad 2 (`Stick` / `D-Pad`) |
| **Pular** | `W` ou Gamepad 1 (`↑`) | `↑` ou Gamepad 2 (`↑`) |
| **Deslizar / Fast-Fall** | `S` ou Gamepad 1 (`↓`) | `↓` ou Gamepad 2 (`↓`) |

> *Nota: Ambos os jogadores podem jogar simultaneamente no mesmo teclado (`WASD` + Setas). Caso apenas 1 Gamepad esteja conectado, o Jogador 2 pode utilizá-lo automaticamente junto das setas direcionais.*

## Arquitetura Técnica e Tecnologias
Projeto desenvolvido na **Unity (`6000.3.25f1`)** em **C#**, aplicando composição por componentes, princípios **SOLID**, *Object Pooling* e testes automatizados.

### Stack e Recursos da Engine
* **Universal Render Pipeline (URP 17.3.0):** Renderização 3D otimizada com SRP Batcher, GPU Instancing nos materiais repetidos, sombras balanceadas e shader customizado de crossfade de Skybox (`Assets/Shaders/SkyboxBlendedCubemap.shader`).
* **Unity Input System (`1.20.0`):** Leitura via *Input Actions* (`Player_Input.inputactions`) com instâncias clonadas por jogador no Split-Screen e detecção por borda de subida por eixo.
* **Cinemachine (`3.1.4`):** Câmera em terceira pessoa, câmera de morte (`ActivateDeathCamera`) e Split-Screen Vertical com `OutputChannels` (`Channel01` e `Channel02`) independentes.
* **TextMeshPro & UGUI:** Menus integrados na cena, loja de personagens, HUD de vida, moedas (`SetText` Zero-GC), distância com destaque de recorde (`DistanceView`) e barras temporizadoras de power-ups (`BarManager`).
* **AudioMixer (`MainAudioMixer.mixer`):** Controle independente de SFX e música, com variação dinâmica de pitch em zumbis, obstáculos, combo de moedas e passos.
* **Unity Test Framework (`EditMode`):** Suíte automatizada em `Assets/Editor/Tests/EndlessModeTests.cs` cobrindo regras *Last Man Standing*, persistência de recordes, integridade e navegabilidade dos padrões de ondas, *Floating Origin* e ciclo climático.

### Integração com IA e Ferramentas Externas
* **Modelagem 3D e Otimização:** Personagens criados com auxílio de **Meshy AI** e **Tripo 3D** e otimizados no **Blender** (`Decimate` preservando Rig e UVs) para a faixa de 18k–21k triângulos.
* **Animações Dinâmicas:** Uso do **Mixamo** para 6 animações base (*Idle, Run, Jump, Slide, Hit/Damage, Death*), com transições rápidas (`0,06s`) e suporte direto a `Slide <-> Jump`.

### Lógica e Scripts Principais (`Assets/Scripts/`)
* **Jogador (Composição em `Assets/Scripts/Player/`):**
  * `PlayerController.cs`: Fachada e orquestrador do jogador.
  * `PlayerMovement.cs`: Corrida, aceleração progressiva, gravidade, pulo (*Jump Buffer* e *Coyote Time*), slide (hitbox e *fast-fall*), *Floating Origin* e áudio de passos.
  * `PlayerHealth.cs`: Vida, dano, cura, invencibilidade temporária e eventos de morte.
  * `PlayerPowerUps.cs`: Timers de `Shield` e `SpeedBoost` e vínculo com `BarManager`.
  * `PlayerInputHandler.cs`: Input System (Single Player e clonagem para Split-Screen) com detecção por borda.
  * `LaneController.cs` e `PlayerManager.cs`: Movimentação lateral constante entre 3 faixas e spawn/pareamento de 1 ou 2 jogadores.
* **Modo Infinite Run (`Assets/Scripts/Endless/`):**
  * `InfiniteBridgeManager.cs`: Fila circular de `BridgeChunk` e `BridgeChunk_Arch`, acompanhamento de água/chuva e controle dinâmico dos postes.
  * `FloatingOriginManager.cs`: Reposicionamento seguro de mundo a cada `500m` sem afetar distância percorrida nem suavidade da Cinemachine.
  * `ObjectPoolManager.cs` e `IPoolable.cs`: Pooling genérico Zero-GC com pré-aquecimento (`EnsurePrewarmed`).
  * `ObstaclePatternData.cs` e `PatternSpawnManager.cs`: 15 ondas com fileiras/arcos de moedas, espelhamento de faixas, garantia de variedade e gap dinâmico por velocidade.
  * `DynamicWeatherAndTimeManager.cs`: Ciclo contínuo de 5 fases climáticas/horárias sincronizando luz direcional, ambiente, Fog Linear, chuva, postes e Skybox blendado.
  * `HighScoreManager.cs`: Persistência de recorde de distância e pontuação via `PlayerPrefs`.
* **Inimigos, Obstáculos e Coletáveis:**
  * `EnemyController.cs`, `ObstacleController.cs` e `Collectibles.cs`: IA de desvio inteligente de obstáculos altos, suporte aos 3 tipos de obstáculo (`LowJumpable`, `HighSlideable`, `FullLaneBlocker`), efeitos de coletáveis e variação dinâmica de pitch.
* **Câmera, UI, Fluxo e Configurações:**
  * `GameFlowManager.cs`, `CameraManager.cs`, `CameraController.cs`, `UIManager.cs`, `BarManager.cs`, `CoinManager.cs`, `HealthBarController.cs`, `DistanceView.cs`, `LevelCompleted.cs`, `MultiplayerMatchManager.cs`.
  * `CurrencyManager.cs`, `SimpleStoreManager.cs`, `SimpleStoreCharacter.cs`, `CharacterSelection.cs`, `PlayerSelectionMenu.cs`, `GameSettings.cs`.
  * `Assets/Scripts/Settings/`: `MenuManager.cs`, `ISettingsManager.cs`, `AudioSettingsManager.cs`, `VideoSettingsManager.cs`, `SettingsDataManager.cs`.

## Como Jogar
1. Acesse a aba **Releases** na lateral direita deste repositório.
2. Faça o *download* do arquivo compactado da versão jogável (`v3.0`) correspondente ao seu sistema operacional.
3. Extraia o conteúdo para uma pasta no seu computador.
4. Execute o binário do jogo:
   * **Windows:** Execute `Bridge-Of-Death.exe` (ou `BridgeOfDeath.exe`, conforme o pacote da release).
   * **Linux:** Dê permissão de execução (`chmod +x Bridge-Of-Death.x86_64`) e execute o binário.

## Como Executar no Editor (Desenvolvimento)
1. Clone este repositório:
   ```bash
   git clone https://github.com/Luan-Diniz02/Bridge-Of-Death.git
   ```
2. Abra o projeto pelo **Unity Hub** utilizando a versão **Unity `6000.3.25f1`** (ou compatível da linha 6000.3).
3. Abra a cena principal unificada em `Assets/Scenes/Game.unity` e pressione **Play**.

## Equipe de Desenvolvimento
Projeto desenvolvido como aplicação prática da disciplina de **Projetos em Engenharia** na **UNIFESSPA**.
* **Desenvolvedores:** Frank Fábio Santos da Silva, Luan Pereira Diniz e Saulo Gomes Martins.
* **Orientador:** Prof. Manoel Ribeiro Filho.
