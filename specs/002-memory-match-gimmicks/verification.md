# Verification: ギミック(連鎖ボーナス・CPUの忘却・特別ペア)

検証日: 2026-12-01 / Unity 6000.6.7f1 / unity-cli (0.19.1) / シーン `MemoryMatch.unity`

## 方法

- **単体テスト**: `unity-cli test --mode editmode --filter MemoryMatch`(Editor を閉じた headless)。
- **実プレイの根拠**: Play 中に `unity-cli raw click_ui_element`(`elementPath=/Canvas/Board/Card_NN`)でクリックし、`get_component_values` で `Game` の `MemoryGameController` の公開フィールドを読む。
- **プローブ**: 単体テストでは `TestHelpers.FindPair`(Logic の `SymbolAt`)でペア位置を決めた。実プレイでも、カードの選択位置を決めるために `eval_csharp` のリフレクションで `SymbolAt` / `SpecialSymbol` / `CpuBrain.Knows` を読んだ。これは検証用の読み取りであり、ゲーム内の「記憶に基づく選択」ではない(区別して記録する)。
- **やっていないこと**: 画面のスクリーンショットの判読(このセッションには画像を読む機構がない)。タイトル画面でのギミック選択UI → 2026-12-15 追加検証で実装・クリック確認済み(下記)。

## 単体テスト(74件、0失敗)

実行: `unity-cli test --mode editmode --filter MemoryMatch --output C:/tmp/green.xml`
結果: `74 tests, 0 failed`。内訳(クラス別、テストケース数):

| クラス | 件数 | 002新規 |
|--------|------|---------|
| ChainTests | 5 | ○ |
| CpuDecayTests | 6 | ○ |
| SpecialPairTests | 6 | ○ |
| 既存12クラス(BoardCursor4, Board4, CpuChoice8, CpuMemory5, FlipRule6, InitialState3, Match5, Mismatch6, Restart5, Result6, Setup1, Title4) | 57 | ― |

**SC-004(回帰)**: 既存のテストファイルは1件も修正・除外していない。既存57件は `RuleSet.Disabled` のまま合格(74件中57件)。

### 新規テスト名と内容(すべて合格)

ChainTests (UT-10)
- `SecondAndThirdConsecutivePair_ScoresDoubleThenTriple` — 1組目100点、2組目+180(90×2)、3組目+240(80×3)
- `ChainMultiplier_IsCappedAtThree` — 4組目以降も倍率3
- `Chain_ResetsWhenTheTurnChangesAfterAMismatch` — 外れ→手番交代で連鎖0、次の成立は×1
- `StartAndRestart_ResetTheChain` — `Start`/`Restart`で連鎖0
- `Disabled_RulesKeepTheBaseScores` — 無効時は1組目100点(=001)

CpuDecayTests (UT-11)
- `DefaultRule_HasNoDecay` — 既定は全て無効、既定忘却率0.2
- `ChanceOfOne_ClearsAllMemory` / `ChanceOfZero_KeepsAllMemory`
- `DefaultChance_ForgetsAboutTwentyPercent` — 3000試行で0.18〜0.22
- `AfterDecay_TheCpuCannotPickFromMemoryItLost` — 忘却後は覚えていないカードから選ぶ
- `WithoutDecay_TheBaseMemoryBehaviourIsUnchanged` — 忘却を呼ばなければ001どおり(AS-08)

SpecialPairTests (UT-12)
- `ExactlyOnePair_IsSpecial_AndDeterministicFromSeed` — シード7でちょうど1組、同じシードで一致
- `SpecialPair_ScoresDouble` — 特別ペアの成立は(直前の残り×10)×2
- `MismatchInvolvingASpecialCard_GivesOpponentThePenalty` — 判定時に相手に+10(10点相当の組が残っているとき、その後の得点も規則どおり)
- `MismatchWithoutASpecialCard_KeepsScoresUnchanged`
- `ChainAndSpecial_DoNotMultiply_TheHigherMultiplierWins` — 掛け算しない、max。連鎖4・特別で倍率4、連鎖2・特別で倍率2
- `Disabled_HasNoSpecialPair`

## 実プレイ(Play)で確認したこと

シード 4242、配置(プローブで読んだ): `GCBAFAEJBFCHGDJDIHEI`(index→絵柄)。特別ペアは絵柄 B = index 2,8。
クリックは EventSystem 経由(`click_ui_element`)。HUDのテキスト画像は判読していないので、数値フィールドで確認した。

| AS | 操作(実際に入力した順) | 期待 | 実際 | 判定 |
|----|------------------------|------|------|------|
| AS-18 | p0が(3,5)成立 → (1,10)成立 → (4,9)成立 | ×1, ×2, ×3 | `s1=100` → `s1=280`(+180=90×2) → `s1=520`(+240=80×3)。`chainMultiplier` は 1→2→3 | 確認済み |
| AS-19 | (0,13)で外れ、1秒後に解決 | 連鎖0、手番交代 | `cur=1`, `chainMultiplier=0`。p1の次の成立は +70(=70×1)で `s2=70` | 確認済み |
| AS-20 | (4,9)の3組目で既に3 | 上限3 | `chain=3` のまま、増分は80×3 | 確認済み(単体テスト) |
| AS-21 | 実プレイでは別ゲームを作っていない | Start/Restartで0 | 単体テストで確認。実プレイのRは未実施 | 単体テストのみ |
| AS-26 | シード4242 | ちょうど1組が特別 | プローブで `SpecialSymbol=1`(絵柄B)。実プレイでそのペア(2,8)を成立 → +120(=6×10×2)で `s1=650` | 確認済み |
| AS-27 | p1が(2,11)で外れ(特別カードを含む) | 判定時にp0へ+10 | `s1` が 520→530 になった(表表示中、解決前) | 確認済み |
| AS-28 | (2,8)成立 | ×2 | +120 = 6×10×2(`chain=1`) | 確認済み |
| AS-29 | 単体テストのみ | 無効時は001どおり | `Disabled_HasNoSpecialPair` 合格。実プレイで無効状態の通しプレイはしていない | 単体テストのみ |
| AS-22〜AS-25 | p0が(0,1)で外れ→CPU手番 | CPU手番の開始時に忘却 | 忘却率1.0で、保留中は `known=5`(記憶あり)、CPU手番開始直後に `known=1`、別の回合では `known=3→0`。Viewの `Rules()` が `CpuDecay=True, ForgetChance=1.0` を渡していることをリフレクションで確認 | 確認済み(View配線+確率1.0)。比率20%は単体テストのみ |

## 正直な記録

1. **罰点のタイミング**: 仕様(AS-27)と実装は「判定時」。実プレイでも表表示の途中(解決前)で +10 が入った。会話での説明は「解決時」と述べていた。仕様の文言が正しい。
2. **HUDの連鎖表示**は実装した(現手番のテキストに `Chain xN` を追加)が、画像を判読していないので**視覚確認は未実施**。数値フィールド `chainMultiplier` での確認のみ。
3. **タイトル画面でのギミック選択UI(FR-018)**: 当初未実装。2026-12-15 追加検証で実装(ToggleChain / ToggleForget / ToggleSpecial、コードで Awake 内に生成、TitlePanel と一緒に Show/Hide)。CLIからは `get_component_values` で `chainBonus`, `cpuDecay`, `specialPair`, `forgetChance` 読める。
4. 実プレイのカード選択は、確率で左右される部分(特別ペアの位置、CPUの記憶)を含む。選択位置を決めるために Logic の `SymbolAt` をリフレクションで読んだ。ゲーム内のViewは表向きの絵柄(`VisibleSymbol`)しか使っていない。
5. 001で未確認のまま残っている項目(実際のキーボード入力、終了後の1・2、CPU戦でのR)はこの検証でも確かめていない。

## 追加検証 2026-12-15(タイトルUI・特別ペア表示・罰点警告 — T-23 / T-25)

環境: Unity 6000.6.4f1(インストール済み版; ProjectVersion 指定の 6000.6.7f1 未インストール)、unity-cli 0.19.1、`UNITY_EDITOR_PATH` 指定。テスト: `74 tests, 0 failed`(green3.xml)。

| AS/FR | 操作 | 期待 | 実際 | 判定 |
|-------|------|------|------|------|
| FR-018 | Play 中 `click_ui_element /Canvas/TitlePanel/ToggleChain`・`ToggleForget`・`ToggleSpecial` | 公開フィールド反転、ラベル更新 | `chainBonus=True, cpuDecay=True, specialPair=True`; Label text = `Chain Bonus: ON` | 確認済み |
| FR-020 | 特別カードを表向き状態で Label 読取(Card_16) | 絵柄 + `*` 标记(表向きのみ) | `label=E*`(非特別カードは标记なし) | 確認済み |
| AS-27 | Card_16(特別)+Card_03 外れ → 保留中 HUD 読取 | 罰点警告、相手に+10 | `pendingSpecialPenalty=True`, TurnText=`Player 1 turn` + `Special penalty +10 -> CPU`; 解決後 `score2` +10(10→20) | 確認済み |
| AS-28 | CPU 特別ペア成立(Card_12,16) | (残り×10)×2 | `score2=220` = 罰点10+10 + 成立200(10×10×2), remaining 9 | 確認済み |
| AS-18〜20 | p0 連続成立(プローブ位置, 9組) | ×1→×2→×3 上限3 | `chainMultiplier=3`, 最終 `score1=1090` vs `score2=220`, ResultText=`Player 1 wins!` | 確認済み |
| FR-022 | 現手番 HUD | 連鎖倍率・罰点表示 | Chain xN / Special penalty ともに TurnText 数値+テキスト読取で確認 | 確認済み |

追加の正直な記録:
- headless Play では `input_keyboard`(virtual device)が `Keyboard.current` まで届かなかった。キーボード C/F/S・終了後の1/2・R は unity-cli からは実証できない(ロジックは unit test のみ)。001 残項目(実键盘・終了後1/2・CPU戦R)は未実証のまま。
- 「Enter Play Mode Options」(domain/scene reload disabled) enabled の Editor 会话では、例外中断した旧会话の Awake 残留状態が `Refresh()` NRE による state 停滞 caused。Editor 进程 restart 后正常。Play 検証前に `editor status` 残留確認・restart 推奨。
- T-24(数字ポップ等の演出)は実装・PlayMode test で検証済み(下記「追加検証 2026-12-15(T-24 演出)」参照)。外れ1秒保留・CPU 間(cpuDelay)は既存。

## 追加検証 2026-12-15(T-24 演出 — PlayMode tests)

実装:
- 逻辑: `MemoryGame.LastMatchPoints` 直近成立点数記録(unit test `LastMatchPoints_RecordsPointsOfMostRecentMatch`: 100 → 180, 合計 280)。
- View: `ScorePop` Text を Awake で生成、成立ペア中点に `+N`(連鎖倍率込み)表示・1.2s 後に fade、外れ保留中 TurnText に "Not matched - shown for 1s"、CPU 手番に "thinking..."。

検証(unity-cli 0.19.1 / Unity 6000.6.4f1): `test --mode playmode --filter PresentationPlayTests` → **3 tests, 0 failed**(`play13.xml`)。editmode 回归 **75 tests, 0 failed**(`green6.xml`)。

| PlayMode test | 挙動 | 結果 |
|---|---|---|
| Match_PopsScoreAtMatchedPair_ThenFades | 成立直後 `ScorePop` active・text=`+100`、1.2s(ゲーム時間)後に inactive | 確認済み |
| ChainMatch_PopsChainMultipliedPoints | 2回目成立 `+180`(9×10×chain×2) | 確認済み |
| Mismatch_ShowsTensionText_ThenCpuThinking | 保留中 pending=true・TurnText "Not matched"、解除後手番 CPU 移転・TurnText "thinking..." | 確認済み |

PlayMode test 陷阱(このセッションで発見・修正):
- UnityTest 内で `SceneManager.LoadScene` 実行すると coroutine 宿主 GameObject  destroyed → NRE。scene 読み込みせず board UI programmatically 構築(`Card_00`…等同名)。
- 反射: `GetMethod(name, BindingFlags.NonPublic)` だけでは private instance method 見つからない(常に null)。`BindingFlags.NonPublic | BindingFlags.Instance` 必須。
- headless Unity ~7000 frames/s で running、frame count 待ちは timer(1.2s/1.0s)に対して useless。timer と同じ `Time.time`(game time)で loop condition。
