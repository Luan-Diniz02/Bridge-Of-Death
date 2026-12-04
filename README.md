# 🌉 Bridge of Death: Sobreviva ou Morra Tentando

[![Unity](https://img.shields.io/badge/Unity-6000.3.25f1-lightgrey.svg)](https://unity.com/)
[![C#](https://img.shields.io/badge/C%23-Programming-blue.svg)](https://docs.microsoft.com/en-us/dotnet/csharp/)
[![URP](https://img.shields.io/badge/Render%20Pipeline-URP-orange.svg)](https://unity.com/srp/universal-render-pipeline)
[![Plataforma](https://img.shields.io/badge/Plataforma-Windows%20%7C%20Linux-green.svg)]()

> **[Clique aqui para ver a apresentação visual do projeto (Gamma)](https://gamma.app/docs/Bridge-of-Death-Sobreviva-ou-Morra-Tentando-8j71j6iu8nrmypj)**

<p align="center">
  <img src="docs/gif/gameplay.gif" alt="Gameplay de Bridge of Death" width="760" />
</p>

## 📖 Sobre o Projeto
**Bridge of Death** é um jogo 3D de sobrevivência e percurso (*runner* em 3 faixas) para desktop (Windows e Linux). O jogador é desafiado a atravessar a tensa **Ponte São Félix** até a **Nova Marabá**, sobrevivendo a um surto viral no ano de 2026 ao longo de um trajeto de **2,1 km**. O foco central é a gestão de recursos, reflexos rápidos para desvio de obstáculos e sobrevivência progressiva.

## 🎮 Jogabilidade e Mecânicas
O objetivo principal é alcançar o final do percurso gerenciando vida, power-ups e velocidade crescente.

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
* **Personagens Jogáveis:** Três sobreviventes inspirados na própria equipe: **Luan (Diniz)** *(personagem inicial)*, **Frank** e **Saulo** *(desbloqueáveis na Loja)*.

## 📸 Capturas de Tela

| Menu Principal e Loja de Personagens | Configurações de Vídeo e Áudio |
| :---: | :---: |
| <img src="docs/screenshots/menu-store.png" alt="Menu Principal e Loja de Personagens" width="420" /> | <img src="docs/screenshots/settings.png" alt="Tela de Configurações" width="420" /> |

<p align="center">
  <img src="docs/screenshots/level-completed.png" alt="Tela de Fim de Partida e Estatísticas" width="540" /><br/>
  <sub><em>Tela de Fim de Partida com estatísticas e cálculo de bônus de moedas</em></sub>
</p>

## ⌨️ Controles

| Ação | Tecla (Jogador 1) |
| :--- | :--- |
| **Mover para a esquerda** | `A` |
| **Mover para a direita** | `D` |
| **Pular** | `W` |
| **Deslizar** | `S` |

> *Nota: O mapa de ações (`Player_Input.inputactions`) já possui mapeamento preparado para um segundo jogador nas setas direcionais (`←`, `→`, `↑`, `↓`) visando suporte futuro a modo multiplayer local.*

## 🛠️ Arquitetura Técnica e Tecnologias
Este projeto foi desenvolvido do zero na **Unity (`6000.3.25f1`)** utilizando **C#**, aplicando princípios **SOLID** e padrão de *Managers* para manter o código modular e extensível.

### 📦 Stack e Recursos da Engine
* **Universal Render Pipeline (URP 17.3.0):** Renderização 3D otimizada com pós-processamento e materiais customizados.
* **Unity Input System (`1.20.0`):** Leitura de controles via *Input Actions* (`Player_Input.inputactions`).
* **Cinemachine (`3.1.4`):** Controle suave de câmera em terceira pessoa e transição automática para câmera de morte (`ActivateDeathCamera`).
* **TextMeshPro & UGUI:** Menus responsivos, loja de personagens, HUD de vida, moedas, distância percorrida (`DistanceView`), barras temporizadoras de power-ups (`BarManager`) e tela de estatísticas.
* **AudioMixer (`MainAudioMixer.mixer`):** Controle independente de volume para efeitos sonoros e trilha sonora, alternando automaticamente entre música do Menu e do *Gameplay* e silenciando efeitos sonoros em pausas/menus.

### 🧠 Integração com IA e Ferramentas Externas
* **Modelagem 3D Original:** Para garantir identidade visual própria, os personagens foram gerados com auxílio de Inteligência Artificial utilizando **Meshy AI** e **Tripo 3D**.
* **Animações Dinâmicas:** Uso do **Mixamo** para 6 animações base (*Idle, Run, Jump, Slide, Hit/Damage, Death*), orquestradas por *Animator Controllers* com parâmetros de transição (`float`/`trigger`/`bool`).
* **Materiais e Cenários:** Texturas realistas para asfalto, concreto, metal e água integradas via Unity Asset Store e configuradas nos *Materials* do cenário da ponte.

### ⚙️ Lógica e Scripts Principais (`Assets/Scripts/`)
* **Jogabilidade e Entidades:**
  * `PlayerController.cs`, `LaneController.cs` e `PlayerManager.cs`: Movimentação em faixas, pulo, aceleração progressiva, gerenciamento de vida/invencibilidade, corrotinas de power-ups e *spawn* do personagem selecionado.
  * `EnemyController.cs` e `ObstacleController.cs`: IA de troca aleatória de faixas, salto sobre obstáculos, ataque ao jogador, *knockback* ao ser derrotado com escudo e colisão com barricadas.
  * `SpawnManager.cs`: Geração procedural periódica de elementos ao longo da pista.
  * `Collectibles.cs`: Interação otimizada por gatilhos (`OnTriggerEnter` verificando a tag `"Player"`), aplicando efeitos de moeda, cura, escudo e velocidade sem colisões físicas rígidas.
* **Câmera, UI e Estado do Jogo:**
  * `CameraManager.cs` e `CameraController.cs`: Vinculação automática das câmeras Cinemachine ao jogador e câmera de morte.
  * `UIManager.cs`, `BarManager.cs` e `DistanceView.cs`: Injeção das barras temporizadoras de power-ups e cálculo da distância percorrida em tempo real.
  * `LevelCompleted.cs`: Controle global das telas de fim de fase e *Game Over*, cálculo de recompensas e registro de moedas.
* **Economia e Loja:**
  * `CurrencyManager.cs`, `CoinManager.cs`, `SimpleStoreManager.cs`, `SimpleStoreCharacter.cs` e `CharacterSelection.cs`: Gestão de moedas na partida, saldo persistente, compra/seleção de personagens e transferência do personagem escolhido entre cenas.
* **Menus e Configurações (`Assets/Scripts/Settings/`):**
  * `MenuManager.cs`, `ISettingsManager.cs`, `AudioSettingsManager.cs`, `VideoSettingsManager.cs` e `SettingsDataManager.cs`: Navegação entre menus (Jogar, Loja, Configurações, Créditos e Sair) e persistência de áudio, tela cheia, resolução dinâmica e contador de FPS.

## 🚀 Como Jogar
1. Acesse a aba **Releases** na lateral direita deste repositório.
2. Faça o *download* do arquivo compactado da versão jogável (`v1.0`) correspondente ao seu sistema operacional.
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
3. Abra a cena inicial em `Assets/Scenes/Menu.unity` e pressione **Play**.

## 👥 Equipe de Desenvolvimento
Projeto desenvolvido como aplicação prática da disciplina de **Projetos em Engenharia** na **UNIFESSPA**.
* **Desenvolvedores:** Frank Fábio Santos da Silva, Luan Pereira Diniz e Saulo Gomes Martins.
* **Orientador:** Prof. Manoel Ribeiro Filho.
