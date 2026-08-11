# 完了済み作業履歴

各バージョンの開発作業詳細を記録します。
利用者向けのリリース要約は `docs/release/release-note.md` を参照してください。

---

## v0.1.0

- WPF MVP 画面を追加（ユーザー検索・詳細表示・mail/department/title 比較・差分確認・処理結果欄）。
- `InMemoryAdService` を追加し、閉域検証向けにデモ運用を可能化。
- `DirectoryServicesAdReadService`（読み取り専用）を追加し、実AD検索・詳細・所属グループ表示に対応。
- `AppPolicy` / `appsettings.json` による `AllowedTargetOuDns` / `ExcludedSamAccountNames` / `EditableAttributes` / `ServiceMode` の制御を実装。
- GitHub Actions に通常ビルド・リリースビルド（手動・version 入力）を追加。

---

## v0.2.0 方針（参照専用強化版）

- 実AD更新機能は実装しない。
- `DirectoryServicesAdWriteService` は実装しない方針。
- 管理者権限ユーザーやサービスアカウントを使った更新実行は対象外。
- グループ追加・削除、GPO編集、ユーザー無効化、退職処理、OU移動、一括更新は対象外。

## v0.2.0 完了

- ユーザー詳細表示項目の拡充（lastLogonTimestamp、accountExpires、userAccountControl の読み取り表示）。
- 所属グループ表示の一覧化・名前順並び替え・コピー性向上。
- グループ検索。
- グループメンバー一覧表示。
- 参照ログ（検索・詳細表示・グループ表示の記録）。
- 検索条件の追加（部署、メール有無、無効ユーザー表示など）。
- 表示項目を `appsettings.json` で制御。
- 最大検索件数（`MaxSearchResults`）の設定化と上限超過時の利用者向けメッセージ表示（ユーザー検索・グループ検索・グループメンバー）。
- ServiceMode ごとの UI 表示制御を `MainWindowViewModel` に移動（`IsReadOnlyMode` / `CanEdit` / `EditControlsEnabled`）。
- mail / department / title の比較 GroupBox を「属性表示・変更予定確認」として用途を明確化。
- `PropertiesToLoad` 最適化：SearchUsers・GetGroupMembers は memberOf を取得しない検索用プロパティセットを使用し、GetUser のみ memberOf を含む詳細用プロパティセットを使用。
- 例外メッセージの利用者向け/管理者向け分離：UI には利用者向けラッパーメッセージ、参照ログには InnerException を含む技術詳細を記録。
- コードベース整理：DirectoryServicesAdLimitedWriteService / AppSettingsBootstrapper / AuditLogService / InMemoryAdService.Future 等の不要ファイルを削除。csproj の除外エントリも削除。
- バグ修正：`InMemoryAdService.GetGroupMembers` が DistinguishedName 渡しで空を返す問題を修正（DN→グループ名への解決を追加）。
- フィールド命名規約修正：`DirectoryServicesAdReadService.Policy` → `_policy`。
- ドキュメント整備：`test-record-v0.2.0.md` を追加、`validation-readonly.md` の設定例に `MaxSearchResults` を追記。
- `IAdFutureOperations` インターフェースと GPO・コンピューター管理モデル（GpoPolicy / GroupGpoStatus / TargetGpoStatus / AdComputer）を削除。`InMemoryAdService` を `IAdService` のみの実装に整理（285行 → 100行）。
- README.md を v0.2.0 向けに更新。

---

## v0.3.0 完了

- 別ユーザーログイン・Domain Admins 判定基盤の追加（`EditorAuthService` / `AuthAuditLogger` / `EditorSession` / `AuthResult`）。
- 編集者ログイン UI（domain\user / PasswordBox / ログイン・ログアウトボタン / セッション状態表示）。
- LDAP バインド認証（パスワード非保持・非ログ）と Domain Admins グループメンバー判定（直接 / ネスト対応）。
- 編集セッション管理（`AppPolicy`: `EditorAuthMode` / `AdminGroupDn` / `AllowNestedAdminGroupMembership` / `EditSessionMinutes`）。
- `DispatcherTimer` による 30 秒周期のセッション期限自動チェック。
- 認証ログ（`auth.jsonl`）への JSON Lines 記録。
- `UserEditPolicyService.Evaluate` に `isSessionActive` パラメーターを追加。
- `MainWindowViewModel` にセッション状態プロパティ・メソッドを追加。
- `docs/planning/roadmap.md` を追加。

---

## v0.4.0 完了

- ユーザー属性限定編集機能の追加（mail / department / title のみ・検証版）。
- 更新前：差分確認 → 再認証ダイアログ（パスワード再入力） → 実行前確認ダイアログ → AD再取得・整合性チェック。
- 更新後：AD再取得して処理結果欄に表示。
- 書き込み監査ログ（`write-audit.jsonl`）の追加（パスワード非記録）。
- `DirectoryServicesAdUserAttributeWriteService` / `IAdUserAttributeWriteService` を追加。
- `WriteAuditLogger` / `WriteAuditEntry` / `UpdateResult` を追加。
- `UserEditPolicyService` に `EvaluateWrite` を追加。
- `ReAuthDialog` / `ConfirmUpdateDialog` を追加。
- `AllowedTargetOuDns` 未設定時は更新不可とする制限を実装。
- 空文字への更新禁止を実装。
- `EditInput_TextChanged` で差分確認状態をクリア（入力変更時に再確認を促す）。
- `MainWindowViewModel` に `IsWriteButtonEnabled` / `SetPendingReady` を追加。
- ServiceMode は追加せず DirectoryReadOnly + セッション有効 + OU設定で更新可能とした。
- パスワードは appsettings.json / ログへの保存なし。更新実行時に再認証ダイアログで入力・即時使用・破棄。
- `docs/operation/validation-user-edit.md` / `config-samples/appsettings.UserAttributeEdit.sample.json` を追加。

---

## v0.4.1 完了

- 更新結果表示の改善：属性ごとに「変更前・変更後・AD再取得値」を縦並びで表示。
- 戻し支援の追加：更新成功後に「戻し候補」を OutputBox 表示 + 「戻し用メモをコピー」ボタン追加。自動ロールバックは対象外。
- `ConfirmUpdateDialog` の改善：DisplayName・実行端末・アプリ起動ユーザー・編集セッションユーザーを追加。変更内容の前後を色分け表示。ボタン文言を「この内容でADを更新する」に変更。
- 差分確認状態の明確化：`WriteButtonDisabledReason` をボタン下に表示（未ログイン・期限切れ・OU外・差分未確認など8種類）。
- `write-audit.jsonl` に `targetDisplayName` / `revertCandidate` を追加。
- エラーメッセージの改善：利用者向けの分かりやすい文言に整理。例外メッセージ直接表示を廃止。
- LogPath 書き込み権限チェック：起動時に検証。不可の場合は起動時警告 + 更新実行前確認ダイアログ。
- `ChangeSet` に `TargetDisplayName` を追加（BuildChangeSet で設定）。
- `docs/operation/validation-user-edit.md` を v0.4.1 向けに更新。
- `docs/operation/deploy.md` に v0.4.x 利用時の注意事項を追加。
- `docs/operation/test-record-v0.4.1.md` を追加。

---

## v0.4.2 完了

- 編集対象属性の見直し：mail / department / title → mail / displayName / sn / givenName（メールアドレス / 表示名 / 姓 / 名）。department / title は編集UIから除外（参照表示は継続）。
- `EditableAttributeDefs` 静的クラスを追加し、属性定義（表示名・LDAPattr）を一元管理。
- `FieldChange` に `LdapAttribute` プロパティ（init）を追加し、`write-audit.jsonl` の `changes` に `ldapAttribute` フィールドを追記。
- 書き込みサービス（`DirectoryServicesAdUserAttributeWriteService`）を LdapAttribute ベースのバリデーションに切り替え（"mail"/"displayName"/"sn"/"givenName" のみ許可）。
- `AdUser` に `Surname`（sn）/ `GivenName`（givenName）プロパティを追加。
- `DirectoryServicesUserMapper` に sn / givenName マッピングを追加。
- `DirectoryServicesAdReadService` の PropertiesToLoad に sn / givenName を追加。
- UI：編集 GroupBox を5行に拡張（メールアドレス / 表示名 / 姓 / 名 / ユーザー名（参照のみ））。`SamAccountNameReadBox` を常時読み取り専用で追加。
- `UserEditPolicyService` の required 属性リストを mail/displayName/sn/givenName に更新。
- `InMemoryAdService` のデモデータに Surname / GivenName を追加。
- 整合性チェック・VerifiedAfterUpdate・BuildSuccessOutput を LdapAttribute ベースに切り替え。
- 差分確認プレビューに `({ldapAttribute})` を表示。
- `FormatUserDetails` に Surname / GivenName を追加。
- `docs/design/retrospective-v0.4.1.md` を追加。
- `docs/design/design-account-expiration.md` を追加（アカウント有効期限の設計方針、v0.4.2 では実装しない）。
- 検索結果 CSV に Surname / GivenName を追加。
- `config-samples/appsettings.UserAttributeEdit.sample.json` の `EditableAttributes` を更新。

---

## v0.5.0 完了

- コンピュータオブジェクト参照・description 限定編集機能の追加。
- コンピュータ検索（Name / DNSHostName / sAMAccountName）・OS フィルタ・description 有無・無効端末表示。
- コンピュータ詳細表示（Name / DNSHostName / OS / Enabled / Description / DN / LastLogon / WhenCreated / WhenChanged）。
- コンピュータ所属グループ表示・クリップボードコピー。
- コンピュータ検索結果 CSV 出力。
- description 限定更新（AllowedComputerOuDns 配下 + Domain Admins セッション必須・空文字禁止・ExcludedComputerNames は更新不可）。
- 禁止操作（意図的に未実装）：無効化・OU移動・削除・グループ変更・GPO編集・パスワードリセット・一括更新。
- 更新フロー：差分確認 → 再認証 → ConfirmComputerUpdateDialog → AD再取得・整合性チェック → 更新 → AD再取得。
- `write-audit.jsonl` に `targetType` / `targetName` / `operationName` フィールドを追加（既存ユーザー更新レコードへの後方互換あり）。
- `AppPolicy` に `AllowedComputerOuDns` / `ExcludedComputerNames` / `EditableComputerAttributes` / `EffectiveComputerOuDns` を追加。
- `AdComputer` モデル / `IAdComputerAttributeWriteService` / `DirectoryServicesAdComputerAttributeWriteService` / `DirectoryServicesComputerMapper` を追加。
- `InMemoryAdService` にデモコンピュータ（PC-001 / PC-002 / SRV-001）と computer メソッドを追加。
- `DirectoryServicesAdReadService` に SearchComputers / GetComputer / GetComputerGroups / BuildComputerChangeSet を追加。
- `MainWindowViewModel` にコンピュータ向け状態プロパティを追加。
- MainWindow に「コンピュータ参照」タブを追加。
- `docs/operation/validation-computer-edit.md` / `config-samples/appsettings.ComputerDescriptionEdit.sample.json` を追加。

---

## v0.6.0 完了

- グループ詳細表示強化：ユーザーメンバー DataGrid（SAM / DisplayName / Mail / Department / Enabled）・コンピュータメンバー数・ネストグループ数・memberOf 表示。
- グループメンバー限定編集：ユーザーのみ追加・削除可能（グループをグループに追加・コンピュータ追加は不可）。
- ステージング UI：追加予定・削除予定リストへの積み上げ、差分確認後のみ更新可能。
- `EditableGroupOuDns` 未設定なら更新不可のセーフガード実装。
- `ProtectedGroupNames` / `ProtectedGroupDns` による保護グループの編集ブロック。
- SAM 検索してユーザー DN を解決してから追加予定リストへ（DN不明ユーザーの追加を防止）。
- 整合性チェック（更新前にAD再取得）。
- 更新フロー（8段階）：変更予定作成（ステージング） → 差分確認 → 再認証 → 実行前確認ダイアログ → 更新前AD再取得・整合性チェック → 更新 → 更新後AD再取得 → 監査ログ出力。
- `write-audit.jsonl` に `targetType: "Group"` / `operationName: "UpdateGroupMembers"` として記録。各 member 変更は `ldapAttribute: "member"`, `before = ""` (追加) または `after = ""` (削除) として個別に記録。
- `AdGroupDetail` / `IAdGroupMemberWriteService` / `DirectoryServicesAdGroupMemberWriteService` を追加。
- `IAdService` に `GetGroupDetail` / `FindUserForGroupAdd` を追加。
- `AppPolicy` に `EditableGroupOuDns` / `ProtectedGroupNames` / `ProtectedGroupDns` を追加。
- 禁止操作（意図的に未実装）：グループ作成・削除・リネーム / グループをグループに追加 / コンピュータをグループに追加 / GPO編集 / OU移動 / 一括更新。
- `docs/operation/validation-group-edit.md` / `config-samples/appsettings.GroupMembershipEdit.sample.json` を追加。
- docs の構成を整理（operation / design / planning / release サブディレクトリへ移動）。
- `config-samples/` に appsettings サンプルを集約。
- `docs/planning/completed-work.md` を追加。

---

## v0.7.0 完了

- 「オペレーション支援」タブを追加（ユーザー所属変更支援）。
- ユーザー検索・選択 → 現在の属性・所属グループを表示。
- 変更予定入力（表示名・姓・名・メールアドレス）。
- グループ追加予定・削除予定リストの積み上げ（同一グループの追加/削除同時ステージングを禁止）。
- 変更予定サマリーを Consolas フォントのテキストとして生成（対象ユーザー・属性変更予定・グループ変更予定・確認事項を含む）。
- サマリーをクリップボードにコピー（決裁書・作業メモ・チケット貼り付け用）。
- 確認チェックリスト（6項目・画面上のみ・永続保存なし）。
- AD更新は直接実行しない設計（ユーザー編集・グループ編集タブへの誘導のみ）。
- 参照ログ（`audit.jsonl`）に `OperationPlanCreated` として記録（write-audit.jsonl には記録しない）。
- `AppPolicy` に `EnableOperationSupport` / `OperationChecklistItems` を追加。
- `ReferenceAuditLogger` に `LogOperationPlan` メソッドを追加。
- 禁止操作（意図的に未実装）: 複数操作の一括実行・ユーザー新規作成・無効化・退職処理・OU移動・パスワードリセット・承認ワークフロー・チェックリストの永続保存。
- docs を v0.7.0 向けに更新（backlog / roadmap / release-note / completed-work）。

---

## v0.8.0 完了

- 「GPOシミュレーション」タブを追加（参照・シミュレーションのみ）。
- 種別選択（ユーザー / コンピュータ / ユーザー + コンピュータ）に応じた入力欄を表示。
- 種別変更でユーザー入力欄・コンピュータ入力欄の表示/非表示を切り替え。
- 対象ユーザーの DN を解決し、OU チェーン（ドメインルート → 上位OU → 所属OU）を構築。
- 対象コンピュータの DN を解決し、同様に OU チェーンを構築（ユーザー+コンピュータ時は重複除去してマージ）。
- 各 OU の `gpLink` 属性を読み取り、リンク先 GPO ごとにリンク有効/強制適用フラグを解析。
- GPO オブジェクト（`groupPolicyContainer`）の `displayName` / `cn` / `flags` を取得し、適用対象（ユーザー/コンピュータ/両方）を判定。
- 結果をDataGrid（GPO名 / GPO ID / 適用対象 / リンク先OU / 有効 / 強制適用 / 備考）に表示。
- 結果のクリップボードコピーと CSV 出力（BOM付きUTF-8）を実装。
- 参照ログ（`audit.jsonl`）に `GpoSimulation` として記録（simulationType / targetUser / targetComputer / resultCount）。
- `IAdService` に `SimulateGpo(string? userSam, string? computerName)` を追加。
- `InMemoryAdService` にデモGPO データを追加（Default Domain Policy / User Desktop Policy / Computer Security Policy）。
- `DirectoryServicesAdReadService` に `SimulateGpo` 実装を追加（ExtractOuChain / ReadGpoLinks / ParseGpLink / ReadGpoInfo / FindObjectDnForSimulation）。
- `GpoSimulationResult` モデルを追加（GpoName / GpoId / AppliesTo / LinkedOuDn / LinkEnabled / Enforced / Remarks）。
- `ReferenceAuditLogger` に `LogGpoSimulation` メソッドを追加。
- 禁止操作（意図的に未実装）: GPO 編集 / GPO リンク変更 / セキュリティフィルタ変更 / WMI フィルタ変更。
- docs を v0.8.0 向けに更新（backlog / roadmap / release-note / completed-work / README）。
- `docs/operation/validation-gpo-simulation.md` を追加。
- 未考慮項目を明記（セキュリティフィルタ / WMIフィルタ / 継承ブロック / ループバック処理 / サイトリンク）。

---

## v0.9.0 完了

- 「ログ確認」タブを追加（audit.jsonl / auth.jsonl / write-audit.jsonl の参照・フィルタリング）。
- ログ種別選択（参照ログ / 認証ログ / 書き込みログ）と「読み込み」ボタンで指定ファイルを読み込み。
- 最大表示行数（`MaxLogDisplayRows`、デフォルト 1000）を末尾から読み取り、超過時に警告表示。
- DataGrid 表示：日時 / 操作 / 対象 / 実行者・編集者 / 成否 / 備考 の6列。
- フィルター機能：日付範囲・成否（すべて / 成功 / 失敗）・操作キーワード・対象キーワード。
- 行選択でJSON詳細ペインに pretty-print 表示（パスワードフィールドはマスク）。
- 詳細のクリップボードコピー・CSV出力（BOM付きUTF-8）。
- 「フォルダを開く」ボタンでエクスプローラー起動。
- 解析エラー行（不正 JSON 等）は "(解析エラー)" として一覧表示し、処理を継続。
- AD更新は一切行わない（読み取り専用タブ）。
- `LogEntry` モデル / `LogReader` 静的クラスを追加。
- `AppPolicy` に `MaxLogDisplayRows`（デフォルト 1000）を追加。
- `ReferenceAuditLogger` コンストラクターに `executor` / `machineName` 省略可能引数を追加し、全ログエントリに記録。
- `MainWindow.xaml.cs` で `ReferenceAuditLogger` コンストラクターに `Executor` / `Environment.MachineName` を渡すよう更新。
- 禁止操作（意図的に未実装）: ログ編集・削除・ログ改ざん検知・ログローテーション・外部DB保存・ログからのAD操作。
- v0.9.0 では新しい AD 更新操作は追加していない。
- docs を v0.9.0 向けに更新（backlog / roadmap / release-note / completed-work / README / docs/README）。
- `docs/operation/validation-log-viewer.md` を追加（取り扱い注意の注記・全14検証項目）。
- `docs/operation/test-record-v0.9.0.md` を追加（検証結果記録様式）。

---

## v0.9.1 完了

- `WriteAuditLogger` の `AppVersion` を "0.9.1" に更新（TODO コメントは維持）。
- `LogReader.ReadLog` を循環バッファ方式に改善（`File.ReadLines` で逐次読み込み → 全行メモリ展開を回避）。
- `MainWindow.xaml`: GPOシミュレーションタブのヘッダーに「（簡易）」を追加。OUリンクからの推定・非考慮項目を注意文に明記。
- `MainWindow.xaml`: ログ確認タブの「ログ選択」GroupBox 内に取り扱い注意文を追加（AD属性・DN等内部情報の注意喚起）。
- `MainWindow.xaml.cs`: オペレーション支援タブのユーザー検索・詳細取得エラーで `ex.Message` を UI に直接表示していた箇所を利用者向け文言に修正。
- `MainWindow.xaml.cs`: GPOシミュレーション実行失敗時に `ex.Message` を UI に露出していた箇所を修正（エラー内容は参照ログへ記録）。
- `MainWindow.xaml.cs`: ログ確認タブの読み込み失敗・フォルダ表示失敗・CSV出力失敗のエラーメッセージを利用者向けに整理。
- `config-samples/appsettings.InMemory.sample.json`: `EditableAttributes` を `mail / displayName / sn / givenName` に修正、`MaxLogDisplayRows` を追加。
- `config-samples/appsettings.DirectoryReadOnly.sample.json`: 同上。
- `config-samples/appsettings.UserAttributeEdit.sample.json`: `MaxLogDisplayRows` を追加。
- `config-samples/appsettings.ComputerDescriptionEdit.sample.json`: `MaxLogDisplayRows` を追加。
- `config-samples/appsettings.GroupMembershipEdit.sample.json`: `MaxLogDisplayRows` を追加。
- `docs/operation/validation-readonly.md`: config 例の `EditableAttributes` を現行版（v0.4.2 以降）に修正、バージョン番号の固有記述を除去。
- README.md を v0.9.1 向けに更新。
- v0.9.1 では新しい AD 更新操作は追加していない。

### v0.9.1 コードレビュー対応 / EnableOperationSupport タブ制御

- `AppPolicyProvider` を全面整理：`ReadInt` / `ReadString` / `ReadBool` / `ReadStringList` / `ReadStringListOrDefault` ヘルパーを追加。
  - `ReadInt` に `ValueKind == JsonValueKind.Number` チェックを追加（文字列値等をフォールバックに落とす）。
  - `ReadInt` に `minValue` 引数を追加（`MaxSearchResults` / `EditSessionMinutes` / `MaxLogDisplayRows` に `minValue: 1` を指定）。
  - `ReadBool` に `fallback` 引数を追加（`GetBoolean()` 直接呼び出しによる例外を回避）。
  - `AllowedComputerOuDns` / `ExcludedComputerNames` / `EditableComputerAttributes` / `EditableGroupOuDns` / `ProtectedGroupNames` / `ProtectedGroupDns` / `EnableOperationSupport` / `OperationChecklistItems` / `MaxLogDisplayRows` を読み込むよう追加（これまで未読込だった）。
- `LogReader.ReadLog` に `maxRows <= 0` の防御ガードを追加。
- `MainWindow.xaml` にオペレーション支援タブの `x:Name="OperationSupportTab"` を追加。
- `MainWindow.xaml.cs` のコンストラクターに `EnableOperationSupport: false` 時にタブを非表示にする処理を追加。

---

## v0.9.2 完了

- `AppPolicyProvider` を全面整理：`ReadInt` / `ReadString` / `ReadBool` / `ReadStringList` / `ReadStringListOrDefault` ヘルパーを追加。
  - `ReadInt` に `ValueKind == JsonValueKind.Number` チェックを追加（文字列値等をフォールバックに落とす）。
  - `ReadInt` に `minValue` 引数を追加（`MaxSearchResults` / `EditSessionMinutes` / `MaxLogDisplayRows` に `minValue: 1` を指定）。
  - `ReadBool` に `fallback` 引数を追加（`GetBoolean()` 直接呼び出しによる例外を回避）。
  - `AllowedComputerOuDns` / `ExcludedComputerNames` / `EditableComputerAttributes` / `EditableGroupOuDns` / `ProtectedGroupNames` / `ProtectedGroupDns` / `EnableOperationSupport` / `OperationChecklistItems` / `MaxLogDisplayRows` を読み込むよう追加（これまで未読込だった）。
- `LogReader.ReadLog` に `maxRows <= 0` の防御ガードを追加。
- `EnableOperationSupport` / `OperationChecklistItems` は設定から読み込む。`EnableOperationSupport` は v0.9.1 でタブ表示制御に反映。`OperationChecklistItems` は引き続き v1.0.0 検討。

---

## v0.9.2 完了

- **`AppPolicy.EditableAttributes` デフォルト値修正**: v0.4.2 で属性が変更されたにもかかわらず、デフォルト値が `["mail", "department", "title"]` のままだった問題を修正。`["mail", "displayName", "sn", "givenName"]` に更新。`appsettings.json` が存在しない場合の動作も正しくなる。
- **`WriteAuditLogger.AppVersion`** を "0.9.2" に更新。
- **`docs/operation/validation-auth.md`**: config 例の `EditableAttributes` を `["mail", "displayName", "sn", "givenName"]` に修正（v0.4.2 以降の実態に合わせて）。`MaxLogDisplayRows: 1000` を追加。
- **`docs/operation/deploy.md`**: "mail / department / title" の記述を "mail / displayName / sn / givenName" に修正。
- **`README.md`**: バージョンを v0.9.2 に更新。`EnableOperationSupport` 説明を「`false` にするとオペレーション支援タブを非表示にします」に更新（UI未反映の注記を除去）。`OperationChecklistItems` 説明を「チェックリスト UI とサマリーには反映されない」に更新。
- **全 config-samples** に `EnableOperationSupport` / `OperationChecklistItems` とその注記（`_*_note` キー）を追加。設定の意味と挙動を config-sample から直接確認できるようにした。
- **`docs/planning/backlog.md`**: 完了済みの「`EnableOperationSupport` タブ表示制御」を除去し、残作業「`OperationChecklistItems` のチェックリスト UI への反映」のみを記載。
- v0.9.2 では新しい AD 更新操作は追加していない。
---

## v0.9.3 完了

- **`ManageAdTool.Tests` を追加**: xUnit による AD 接続なし単体テストプロジェクトを追加し、既存プロジェクトを参照する構成にした。
- **AppPolicyProvider テスト**: 主要設定、数値上限、OU/グループ保護設定、`EnableOperationSupport`、不正型・0以下のフォールバックを検証。
- **UserEditPolicyService テスト**: ユーザー未選択、除外ユーザー、許可 OU 外、`EditableAttributes` 不足、`DirectoryReadOnly` のセッション状態、`EvaluateWrite` の更新可否条件、条件充足時のみ編集・更新可を検証。
- **LogReader / 監査ロガー テスト**: 存在しないファイル、壊れた JSON 行、`maxRows` 上限、`maxRows <= 0`、password キーマスク、認証ログの password 非出力、書き込みログの `targetType` / `operationName` / `ldapAttribute`、参照ログの `executor` / `machineName`、書き込み失敗時の `false` を検証。
- **ChangeSet / InMemoryAdService / 書き込みサービス事前バリデーション テスト**: ユーザー・コンピュータ差分生成、LDAP 属性名、検索、グループメンバー取得、GPO ダミー結果、実 AD 接続前の許可外属性・空文字 description 拒否を検証。
- **ドキュメント更新**: 自動テストは AD 接続を伴わない単体テストであり、実 AD 検証は引き続き validation docs に従うことを明記。今後のテスト拡張候補を backlog に追加。
- **`WriteAuditLogger.AppVersion`** を "0.9.3" に更新。
- v0.9.3 では新しい AD 更新操作は追加していない。

---

## v0.9.4 完了

- **利用者向け操作説明書追加**: `docs/operation/user-manual.md` を追加し、起動、ServiceMode 確認、ユーザー・コンピュータ・グループの検索/詳細表示、限定編集、GPOシミュレーション、オペレーション支援、ログ確認、CSV出力、注意事項を整理。
- **管理者向け設定手順追加**: `docs/operation/admin-manual.md` を追加し、配置先例、`appsettings.json`、config-samples、OU 制限、保護/除外設定、Domain Admins 認証、ログ、検証用 OU から始める運用手順を整理。
- **トラブルシューティング追加**: `docs/operation/troubleshooting.md` を追加し、起動不可、検索不可、認証失敗、編集不可、更新不可、ログ、CSV、GPOシミュレーション、self-contained 版の確認点を整理。
- **operation 配下の案内整理**: `docs/operation/README.md` を更新し、操作・運用手順、検証手順、検証結果記録へのリンクを整理。
- **README / docs ガイド更新**: `README.md` と `docs/README.md` から利用者向け操作説明書、管理者向け設定手順、トラブルシューティングへたどれるよう更新。
- **planning / release docs 更新**: `roadmap.md`、`backlog.md`、`release-note.md` を v0.9.4 の運用準備に合わせて更新。
- v0.9.4 では実装コード、AD 操作ロジック、新しい AD 更新機能、build.yml トリガーは変更していない。

---

## v0.9.5 完了

- **リリース ZIP 構成整理**: `release-build.yml` を更新し、`ManageAdTool-vX.Y.Z/` 配下に `ManageAdTool.exe`、`appsettings.json`、`README.md`、`config-samples/`、`docs/` を含める構成に整理。
- **README / docs / config-samples 同梱確認**: release workflow に必須パス検証を追加し、主要 docs、operation manuals、validation docs、planning docs、release note、用途別 config-samples が含まれることを確認するようにした。
- **appsettings.json 安全側初期値整理**: 配布用 `appsettings.json` を OU 許可リスト空、`EditorAuthMode: "None"`、安全な `LogPath` / `MaxSearchResults` / `MaxLogDisplayRows` に整理。ServiceMode は起動時に選択する方式へ変更。
- **config-samples 整理**: 用途別サンプルに `_sample_note` を追加し、example.local のサンプル DN とコピー後編集が前提であることを明確化。
- **deploy.md 更新**: GitHub Releases からの ZIP 取得、閉域端末への持ち込み、展開、appsettings 編集、InMemory 起動確認、DirectoryReadOnly 参照確認、検証用 OU からの編集開始、ログ権限確認を整理。
- **admin-manual.md 配布手順補強**: 配布 ZIP 推奨構成、配布後の環境別 `appsettings.json` 編集、config-samples のコピー運用、編集機能利用時の `EditorAuthMode: "DomainAdmins"` 原則を追記。
- v0.9.5 では AD 操作ロジック、UI 機能、新しい AD 更新機能、build.yml トリガーは変更していない。

---

## v1.0.2（未リリース・ソースコード見直し）

機能追加は行わず、既存バグの修正と重複コードの整理のみを行った。AD 更新の対象範囲（ユーザー: mail / displayName / sn / givenName、コンピュータ: description、グループ: メンバー追加・削除）は変更していない。

### バグ修正

- **`SearchResultCollection` の解放漏れ**: `DirectoryServicesAdReadService` の各検索が `DirectorySearcher.FindAll()` の戻り値を破棄していなかったため、検索を繰り返すとネイティブハンドルが残っていた。共通検索処理 `Search<T>` に集約し `using` で確実に解放するようにした。
- **`MaxSearchResults` が検索ベースごとの上限になっていた**: 許可 OU を複数設定した場合、上限が OU ごとに適用され合計件数が上限を超え、「上限に達しました」表示も実態と合っていなかった。全ベース合計の上限として扱うようにした。
- **CSV 出力の失敗でアプリが落ちる**: ユーザー検索・コンピュータ検索・未ログイン確認・GPOシミュレーションの CSV 出力が `File.WriteAllText` を例外処理なしで呼んでいたため、書き込み権限がない保存先を選ぶと未処理例外になっていた。ログ確認タブと同じく失敗時はメッセージと参照ログに記録するよう共通化した。
- **クリップボードコピーの失敗でアプリが落ちる**: 他プロセスがクリップボードをロックしている場合の `Clipboard.SetText` 例外を処理していなかった。共通処理でメッセージ表示に留めるようにした。
- **未ログイン確認 CSV の対象取り違え**: 検索後に対象コンボボックスを切り替えると、検索していない側を出力対象と判定して「結果がありません」となっていた。最後に検索した対象を保持して出力するようにした。
- **グループメンバー追加時の検索エラーが記録されない**: `_ = FormatErrorForLog(ex);` で結果を捨てていたため参照ログに残らなかった。参照ログへ記録するようにした。
- **`whenCreated` / `whenChanged` が文字列で返る環境で例外**: `DateTimeStyles.AssumeUniversal` のみの解析結果（Kind=Local）を `new DateTimeOffset(dt, TimeSpan.Zero)` に渡していたため、UTC 以外のタイムゾーンの端末で `ArgumentException` になり得た。UTC へ正規化してから変換するようにした。
- **`MaxLogDisplayRows` 過大設定時のメモリ確保**: `LogReader.ReadLog` が読み込み前に `maxRows` 件分の配列を確保していたため、設定ミスで大きな値を指定するとログ読み込み前に大量メモリを確保していた。実際の行数分だけ保持する方式に変更した。
- **監査ログのバージョンが固定値**: `WriteAuditLogger` の `AppVersion` と戻し用メモの版数が固定文字列（1.0.0 / v0.4.2 / v0.5.0）で、リリース版数と一致しなかった。`AppInfo.Version` としてアセンブリバージョン（release-build の `-p:Version`）から取得するようにした（v0.9.3 以来の TODO を解消）。
- **ログイン不可時の案内が不正確**: DirectoryReadOnly で `EditorAuthMode` / `AdminGroupDn` が未設定の場合も「InMemory モードでは認証は使用できません」と表示していた。設定不足とモード不一致を切り分けて案内するようにした。
- **`AppPolicyProvider`**: `AllowNestedAdminGroupMembership` のフォールバックがリテラル `false` を参照していたため、既定値の変更が反映されない状態だった（既定値参照に統一）。

### リファクタリング

- **更新フロー共通化**: ユーザー・コンピュータ・グループの各限定更新で重複していた再認証処理（ダイアログ → 認証 → Domain Admins 判定 → セッションユーザー一致確認）を `TryReAuthenticateForWrite()` に集約し、監査ログ書き込み不可時の確認も `ConfirmProceedWithoutAuditLog()` に共通化した。
- **CSV 出力共通化**: 保存ダイアログ・UTF-8 BOM 書き出し・失敗処理・参照ログ記録を `ExportCsv(...)` に集約した（5 か所）。
- **AD 属性読み取り共通化**: ユーザー／コンピュータのマッパーで重複していた `SearchResult` からの属性取得・FILETIME 変換・`IADsLargeInteger` 変換・CN 抽出を `AdProperty` に集約した。
- **差分生成共通化**: `InMemoryAdService` と `DirectoryServicesAdReadService` に同一実装で重複していた差分生成を `AdChangeSetFactory` に集約し、コンピュータの description 属性定義を `EditableComputerAttributeDefs` として中央定義に追加した。
- **参照ログ書き込み共通化**: `ReferenceAuditLogger` の 3 メソッドで重複していたディレクトリ作成・追記・例外処理を `Append(object)` に集約した。
- **不要な間接層の削除**: `_ad.BuildChangeSet` を素通しするだけの `UserAttributeCompareUseCase` を削除した。
- **選択オブジェクトのローカル退避**: 更新処理中に選択が変わった場合でも同一対象を扱うよう、`_selected` / `_selectedComputer` / `_selectedGroup` をローカル変数へ退避するようにした（null 検査後のフィールド参照も解消）。
- **RootDSE 問い合わせのキャッシュ**: `defaultNamingContext` を検索ごとに取得していたため、初回のみ取得して再利用するようにした。
- **`ResolveGroupDistinguishedName`**: 同一条件のグループ検索を 2 回実行していたため 1 回に整理した。
- **セッションタイマーの停止**: ウィンドウクローズ時に `DispatcherTimer` を停止・購読解除するようにした。

### 補足

- `GetGroupDetail` の backlink フォールバック（`member` 属性が読めない環境）で、コンピュータ・ネストグループのメンバー取得にも `MaxSearchResults` の上限が適用されるようになった（ユーザーは従来から上限適用）。
- 自動テストは AD 接続を伴わない単体テストのみで、実 AD 動作は引き続き `docs/operation/validation-*.md` に従って確認する。

---

## v1.0.2（未リリース・ソースコード見直し 2 回目）

引き続き機能追加は行わず、職員が通常の業務で困る不具合の修正と、重複コード・不要コードの整理のみを行った。
AD 更新の対象範囲（ユーザー: mail / displayName / sn / givenName、コンピュータ: description、グループ: メンバー追加・削除）は変更していない。

### バグ修正

- **`appsettings.json` が読み込まれないことがある**: 設定ファイルをカレントフォルダ基準（相対パス）で読んでいたため、ショートカット起動や「管理者として実行」でカレントフォルダが変わると設定が丸ごと無視され、OU 制限・除外アカウント・ログ出力先がすべて既定値になっていた。exe と同じフォルダの `appsettings.json` を優先して読むようにし、`ManageAdTool.csproj` でビルド出力にも配置するようにした。
- **メンバー数の多いグループを選ぶと画面が固まる**: グループ詳細でメンバー DN を 1 件ずつ AD に問い合わせていたため、数百人規模のグループで数十秒画面が応答しなくなっていた。DN を 50 件ずつまとめて 1 回の検索で解決するようにし、問い合わせ回数を約 1/50 に削減した。まとめて取得できなかった DN のみ従来どおり個別に取得する。また、1 件読めないメンバーがあってもグループ詳細全体が失敗しないようにした。
- **グループのユーザーメンバー一覧が編集できてしまう**: 一覧が読み取り専用になっておらず、末尾に空の新規行が表示され、セル編集や Delete キーで行が消せる状態だった（AD は変更されないため、画面と AD の内容が食い違って見える）。読み取り専用・行追加削除不可にした。
- **メンバー更新後に件数表示が古いまま**: グループのメンバー更新に成功しても「ユーザー N 名　合計 M 件」が更新前の件数のままだった。更新後の再取得結果で表示し直すようにした。
- **検索し直しても前の対象の値が残る**: ユーザー詳細・コンピュータ参照タブで再検索して選択が外れると、編集欄・詳細欄に前の対象の値が残っていた。選択が外れた時点で表示を消すようにした。
- **オペレーション支援タブで別ユーザーのサマリーを作ってしまう**: 再検索しても対象ユーザーの表示・変更予定が残るため、画面には新しい検索結果、サマリーには前のユーザーという状態になり得た。選択が外れた時点で対象と変更予定を消すようにした。あわせて、検索語 1 文字で無言で 0 件になっていた点を「2 文字以上」の案内に変更し、検索件数と検索失敗も他タブと同じく結果欄・参照ログに記録するようにした。
- **ログ確認の期間フィルターが効かない行があった**: 日時を読み取れない行（解析エラー行など）が期間指定に関係なく常に表示されていた。期間を指定した場合は除外するようにした。
- **AD 問い合わせ中に画面が固まったように見える**: ユーザー検索・詳細表示、コンピュータ検索・詳細表示、グループ検索、ログイン、ログ読み込み、オペレーション支援の検索で待機カーソルが出ていなかった。共通の `WaitCursor()` で統一した。
- **GPO シミュレーション失敗時の参照ログ**: 失敗時に成功時と同じ `GpoSimulation`（結果 0 件）も記録していたため、ログ上は実施済みに見えていた。失敗時は `GpoSimulationError` のみ記録するようにした。

### リファクタリング

- **LDAP 文字列処理の共通化**: 3 か所に同じ実装があったフィルター値のエスケープと OU 配下判定を `Services/LdapText.cs` に集約した。
- **結果表示の共通化**: ユーザー用・コンピュータ用でほぼ同一だった差分確認表示、更新成功表示、戻し用メモの組み立てを 1 つずつに統合した。
- **CSV 生成の共通化**: 6 か所で重複していた「ヘッダー行＋各行をダブルクォートで囲む」処理を `BuildCsv(...)` に集約した。
- **未使用コードの削除**: 画面から呼ばれていない `IAdService.SearchUsers(string)` と `IAdService.GetGroupMembers(...)` を実装ごと削除した（テストは残る API に合わせて更新）。
- **不要な状態の削除**: 差分確認済みかどうかを ViewModel と重複して保持していた `_pending` / `_pendingComputer` を削除した。
- **表示処理の整理**: ユーザー／コンピュータ／グループ／ログの「表示する」「消す」処理をそれぞれ 1 か所にまとめ、ListBox の再設定も共通化した。

### 補足

- 戻し用メモの見出しがユーザー・コンピュータで共通形式になった（コンピュータは `対象: <名前>（コンピュータ）`）。記録される戻し値そのものは変更していない。
- 自動テストは AD 接続を伴わない単体テストのみで、実 AD 動作は引き続き `docs/operation/validation-*.md` に従って確認する。特に今回はグループ詳細の取得方法を変更したため、`docs/operation/validation-group-edit.md` / `validation-group-member-edit.md` の確認を推奨する。
- `build.yml` のトリガーを `push`（main merge 後）から `pull_request`（PR 作成・更新時）に変更した。PR の時点でビルド・テスト結果を確認できるようにし、main merge 後の重複実行はしない運用にした。
