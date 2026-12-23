# Apodofos.Tests

Folder `tests/Apodofos.Tests`. References: Apodofos.Core, Apodofos.Host, Apodofos.Local. Packages: coverlet.collector, Microsoft.NET.Test.Sdk, xunit, xunit.runner.visualstudio.

## AnalysisScoreboardTests

*class* in `tests/Apodofos.Tests/AnalysisScoreboardTests.cs`

C02 synthetic measurement matrix. Each case plants one problem in an otherwise quiet synthetic report; quiet controls are the same layouts with the problem indicators reduced or removed.

- `void SyntheticProblemScoreboardIsStable()`

## ScoreboardArrayExtensions

*class* in `tests/Apodofos.Tests/AnalysisScoreboardTests.cs`

- `static void SetAt(this string[] cells, int index, string value)`

## AshTests

*class* in `tests/Apodofos.Tests/AshTests.cs`

ASH report support. Fixtures are synthetic (TESTDB19 / testhost01) and mirror the documented ashrpt.sql layouts.

- `void AshWordingNeverSaysDbTimeInPlanOrFindingTitles(bool html)`
- `void ParallelFindingWithoutPxEventsNeverPrintsAnEmptyEventName()`
- `void ParallelFindingNamesTheTopPxEventWhenThereIsOne()`
- `void AwrWordingStillSaysDbTime()`
- `void ProviderRecognisesAshReports(bool html)`
- `void AwrAndStatspackAreNotTakenForAsh()`
- `void HeaderFactsAreRead(bool html)`
- `void KeyTablesAreRecognised(bool html)`
- `void HotEventScenarioProducesTheExpectedFindings(bool html)`
- `void SqlSnippetsUseTheAshWindowAndNoAwrOnlyPlaceholders()`
- `void TextAndHtmlVariantsAgree()`
- `void ChartsExistAndAreReferencedConsistently()`
- `void SummaryAndKpisSpeakAsh()`
- `void NoRuleFailsAndAwrRulesDoNotRun()`
- `void TextParserNeverThrowsOnGarbage()`
- `void HistoryDataSourceIsDetected()`
- `void LocalRealWorldSamplesAnalyzeWhenPresent()` — Third-party reports live outside the repository (git-ignored) and are never committed; the test is skipped when absent.

## CliTests

*class* in `tests/Apodofos.Tests/CliTests.cs` — extends or implements IDisposable

Runs the real apodofos CLI (built on demand) as a child process.

- `CliTests()`
- `void Dispose()`
- `void ExitCode0_TextSummary()`
- `void ExitCode0_Help()`
- `void Version_PrintsProductAndEdition()`
- `void License_PrintsNoticesWithoutReport()`
- `void ExitCode1_Usage(string args)`
- `void ExitCode2_MissingFile()`
- `void ExitCode3_NotAnAwrReport()`
- `void HtmlOutput_IsSelfContained_NoExternalUrls()`
- `void HtmlOutput_CarriesTheBuildVersion()`
- `void ScriptOutput_IsTextWithSql()`
- `void JsonOutput_RoundTrips(bool ebs)`
- `void ExitCode0_ShowsFormatNoteWarningsAndNotReliableHealth()`
- `void ExitCode0_HeaderHasNoEmptyInstanceParentheses()`
- `void JsonCarriesTheReliabilityFields()`

## ContainerTextLayoutTests

*class* in `tests/Apodofos.Tests/ContainerTextLayoutTests.cs`

The 80-column text layout of a 19c container database: headings repeated on every page, entries printed over several lines, the container on a line of its own, names cut off. Synthetic reports, invented names and figures.

- `void ATableThatContinuesOnTheNextPageIsOneTable()`
- `void ALoadProfilePrintedDirectlyUnderAnotherTableIsReadAndTheOtherTableKeepsItsRows()`
- `void SqlTextIsJoinedWithoutBreakingWordsAndTheContainerHasItsOwnColumn()`
- `void EntriesPrintedOverTwoLinesBecomeOneRow()`
- `void ShortenedHeadingsAndNamesGetTheirFullForm()`
- `void TheParametersOfTheInstanceWinOverThoseOfAPluggableDatabase()`
- `void ActivitySectionsWithThreeAndFourHeadingLinesAreRead()`
- `void TheAddmReportBehindTheReportIsNotReadAsTables()`
- `void TheHiddenCauseIsFoundInBothReports()`
- `void AReportThatOracleCouldNotFinishIsCalledIncomplete()`
- `void OraclesOwnStatementsAreTold(string sql, bool own)`
- `void EventNamesThatWereCutOffAreCompletedOnlyWhenOneEventFits()`
- `void ACutOffObjectNameIsSearchedByItsBeginning()`

## CoverageTests

*class* in `tests/Apodofos.Tests/CoverageTests.cs`

Enforces docs/coverage-matrix.md: every section a parser produces is classified in CoverageMap, every "core" section has a real consumer (rule, chart, KPI or header extractor), and the consumers named in the map exist in the source.

- `void EverySectionTheParsersProduceIsClassified()`
- `void EveryCoreSectionHasARealConsumer()`
- `void CoreSectionsSeenInFixturesAreActuallyPresent()`
- `void ConsumersNamedInTheMapExistInTheSource()`
- `void RuleConsumersReallyReferenceTheirSection()`
- `void CoverageMatrixDocumentExists()`

## DashboardTests

*class* in `tests/Apodofos.Tests/DashboardTests.cs`

- `void AboutBoxHasAVersionLineTheDesktopHostCanFill()`
- `void SqlAndScriptTabsArePagedSoTheirScrollbarsStayInView()`
- `void JsonPayloadIsCamelCaseAndScriptSafe()`
- `void NoExternalResourceLoads(DashboardMode mode, bool withData)`
- `void SummaryShowsKeyNumbersBeforeFixFirst()`
- `void ExportContainsAllSections()`

## DeveloperDocumentationTests

*class* in `tests/Apodofos.Tests/DeveloperDocumentationTests.cs`

Keeps docs/developer/reference in step with the source: run python tools/make-documentation.py when this fails.

- `void Class_reference_lists_every_type_and_nothing_that_is_gone()`
- `void No_member_signature_in_the_class_reference_is_cut_off()`
- `void The_developer_documentation_is_about_the_Community_Edition_only()`
- `void Every_user_interface_function_is_described_and_listed()`

## DocCatalogTests

*class* in `tests/Apodofos.Tests/DocCatalogTests.cs`

Offline checks of the embedded documentation catalog. No network access: links are verified by tools/verify-doc-links.ps1.

- `void CatalogIsLoadedAndLarge()`
- `void IdsAreUniqueAndWellFormed()`
- `void UrlsAreHttpsOnOracleDocsOrDocumentedLocalReference()`
- `void SummariesAreShortOriginalAndNonEmpty()`
- `void EveryReportKindHasEntries(ReportKind kind)`
- `void StatspackHasOfflineReferenceAndAshHasItsChapter()`
- `void KeywordSearchFindsExpectedEntry(string query, string expectedId)`
- `void SearchFiltersByKindAndTag()`
- `void SectionIndexMapsKnownReportSectionTitles()`
- `void DocLinkerAddsDocsToExampleReports(string path)`
- `void DocLinkerMatchesKeywordsAndKeepsExistingDocs()`
- `void CatalogJsonRoundTrips()`
- `void ExistingOracleDocsConstantsAreStillPresent()`

## HardeningTests

*class* in `tests/Apodofos.Tests/HardeningTests.cs`

Damaged or hostile report files must be refused or read safely, never crash the program.

- `void DeeplyNestedHtml_IsRefusedQuickly(string open, string close, int n, bool closed)`
- `void ModeratelyNestedHtml_StillParses()`
- `void NonFiniteNumbers_AreNotNumbers(string text)`
- `void ReportWithNonFiniteCell_StillLoads(string value)`
- `void ContentSecurityPolicy_ComesFirstWhateverTheMarkup(string before, string after)`
- `void ExportedDashboard_CarriesTheReportWithThePolicyFirst()`
- `static TheoryData<string> AshFiles`
- `void MutatedAshTables_NeverBreakARule(string name)` — Blanks one column, or keeps one row, of every table in turn: no rule may fail on what is left.

## FakePlatform

*class* in `tests/Apodofos.Tests/HostTests.cs` — extends or implements IHostPlatform

- `bool IsClosed`
- `string DataDirectory`
- `List<string> Scripts`
- `List<(HostMessageKind Kind, string Text)> Messages`
- `List<string> Titles`
- `List<bool> BusyStates`
- `List<string> Clipboard`
- `int Prints`
- `int OpenDialogs`
- `string? NextOpen`
- `string? NextSave`
- `Func<Task>? OnOpenDialog`
- `async Task<string?> PickOpenFileAsync(string title, IReadOnlyList<FileFilter> filters)`
- `Task<string?> PickSaveFileAsync(string title, IReadOnlyList<FileFilter> filters, string suggestedName)`
- `Task SetClipboardAsync(string text)`
- `Task PrintAsync()`
- `List<string> OpenedUrls`
- `bool PdfSupported`
- `List<string> PdfPaths`
- `Task<bool> PrintToPdfAsync(string path)`
- `Task OpenUrlAsync(string url)`
- `Task ShowMessageAsync(HostMessageKind kind, string text)`
- `void SetWindowTitle(string title)`
- `Task RunScriptAsync(string script)`
- `void SetBusy(bool on)`

## HostTests

*class* in `tests/Apodofos.Tests/HostTests.cs` — extends or implements IDisposable

The shared host logic (session, router, recent store) driven through a fake shell: nothing here needs Windows.

- `HostTests()`
- `void Dispose()`
- `async Task PageReadyPushesVersionAndRecentThenOpensTheCommandLineFile()`
- `async Task AFileRequestedBeforeThePageIsReadyIsOpenedWhenItBecomesReady()`
- `async Task BusyOverlayIsShownDuringLoadAndAlwaysHidden()`
- `async Task AFailedLoadKeepsTheOpenReportAndExplainsWhy()`
- `async Task ALoaderThatThrowsBecomesAnErrorNotification()`
- `async Task APartialReportIsShownWithAWarning()`
- `async Task ASecondLoadWhileBusyIsIgnored()`
- `async Task ReanalyzePassesTheForcedProviderForTheOpenFile()`
- `async Task OpenMessageShowsTheDialogAndLoadsThePickedFile_CancelLoadsNothing()`
- `async Task AnOpenDialogCannotBeOpenedTwice()`
- `async Task OpenPathAndDropFileLoadTheirFiles()`
- `async Task CopyAndPrintReachTheShell_EmptyCopyIsIgnored()`
- `async Task MalformedOrUnknownMessagesAreIgnoredSilently(string json)`
- `async Task AFailingActionIsReportedToTheUser()`
- `async Task ExportsNeedSomethingToExport()`
- `async Task ExportsWriteUtf8WithoutBom()`
- `async Task ARemovedOrClosedWindowReceivesNothingMore()`
- `async Task AWindowClosedDuringTheLoadReceivesNothing()`
- `async Task APageReadyEventRaisedTwiceInitialisesOnce()`
- `async Task ReanalyzeWithoutAProviderIsIgnored()`
- `void OnlyHttpsOracleDocumentationLinksMayLeaveTheApp(string? url, bool allowed)`
- `async Task OpenUrlOpensAllowedLinksAndRefusesTheRest()`
- `async Task SavePdfNeedsAReport_AsksForAPath_AndExplainsWhenTheShellCannotDoIt()`
- `void RecentListKeepsFiveNewestFirstWithoutCaseInsensitiveDuplicates()`
- `void TheRecentListOfOlderVersionsIsImportedFromWindowJsonOnce()`
- `void CorruptSettingsFilesNeverThrow(string content)`
- `async Task RecentMessagesRemoveAndClearAndMarkMissingFiles()`

## IntelligenceTests

*class* in `tests/Apodofos.Tests/IntelligenceTests.cs`

Confidence, data quality, cross-checks, root-cause groups and the "Fix first" plan.

- `void EveryFindingHasConfidenceAndReducedConfidenceExplainsWhy()`
- `void ShortWindowLowersConfidenceOfMeasuredFindings()`
- `void InconsistentTimeModelBecomesALowConfidenceFindingNotACrash()`
- `void ImpossibleCpuAndWaitClassNumbersAreFlagged()`
- `void HostIoFindingRequiresDatabaseUserIoCorroboration()`
- `void MissingSectionsNeverThrowAndAreReported()`
- `void RootCauseGroupsAreConsistent()`
- `void RowLockSymptomIsLinkedToTheDmlThatCausesIt()`
- `void ActionPlanIsRankedBoundedAndTraceable()`
- `void NewFieldsSerializeToJsonWithoutNaN()`

## LocalCorpusTests

*class* in `tests/Apodofos.Tests/LocalCorpusTests.cs`

Regression tests over the git-ignored EXAMPLES-local corpus (real third-party reports). They return early when the folder is absent, so a clean checkout stays green; the reports are never copied into the repo.

- `static string? CorpusDir()`
- `static List<string> CorpusFiles()`
- `void EveryLocalReportAnalyzesCleanly()`

## LocalShellTests

*class* in `tests/Apodofos.Tests/LocalShellTests.cs`

- `void OnlyLoopbackAddressesAreAccepted(string address, bool accepted)`
- `void WrongAndMissingTokensAreRejected()`
- `void ExactSessionTokenIsAccepted()`

## LocaleTests

*class* in `tests/Apodofos.Tests/LocaleTests.cs`

Number-format handling: the same report rendered in US, German, French (NBSP and narrow NBSP), Swiss, Indian and Spanish layouts must produce the same findings and metrics as the US original; only the "number format" note may differ.

- `static string Project(AnalysisResult a)` — Everything a user sees as a result, except text that echoes the raw cells or the format note.
- `static IEnumerable<object[]> AllLocales()`
- `void AwrHtmlGivesTheSameAnalysisInEveryNumberFormat(NumStyle style)`
- `void AwrTextGivesTheSameAnalysisInEveryNumberFormat(NumStyle style)`
- `void AshHtmlGivesTheSameAnalysisInEveryNumberFormat(NumStyle style)`
- `void AshTextGivesTheSameAnalysisInEveryNumberFormat(NumStyle style)`
- `void StatspackGivesTheSameAnalysisInEveryNumberFormat(NumStyle style)`
- `void TheDetectedFormatIsStatedInTheResult()`
- `void CommaDecimalsAreNotReadAsThousands()`
- `void AGermanReportRoundTripsThroughTheLoaderValues()`
- `void AReportWithOnlyAmbiguousCellsIsMarkedPoorAndNothingIsEscalated()`
- `void ConflictingFormatsInOneReportAreAmbiguous()`
- `void StrayTokensDoNotMakeALongReportAmbiguous()`
- `void NlsNumericCharactersBreaksATie()`
- `void ParsesEveryConvention(string text, NumberConvention c, double expected)`
- `void RejectsMalformedNumbersInsteadOfGuessing(string text, NumberConvention c)`
- `void MixedDecimalReportsReadTheOtherDecimalCharacter(string text, NumberConvention c, double expected)`
- `void MixedDecimalReportsStillRejectGarbage(string text, NumberConvention c)`
- `void MixedDecimalReportsKeepThousandsGroupsAndTheirOwnStyle()`
- `void AReportPrintingBothDecimalCharactersIsDetectedAsMixed()`
- `void NumbersRoundTripThroughEveryFormat()`
- `void ElapsedUnitsInOtherLanguagesAreUnderstood(string text, NumberConvention c, double minutes)`
- `void TimestampsInOtherLanguagesAreRecognised(string text)`
- `void MonthNamesOfEveryLanguageMapToTheRightMonth(string text, int month)`
- `void TwelveHourClocksAreRead(string text, int hour)`
- `void GarbageIsRejectedWithoutThrowing(string text)`

## NeverConnectsTests

*class* in `tests/Apodofos.Tests/NeverConnectsTests.cs`

The Community Edition reads report files. It never connects to a database, never collects live data and never connects to the internet. These tests fail as soon as code or a package that could do so is added.

- `void OnlyTheKnownPackagesAreUsed()`
- `void NoCodeOpensAConnection()`
- `void TheAnalysisIsBuiltWithoutNetworkOrDatabaseLibraries(string assembly)`
- `void TheLocalWindowListensOnThisComputerOnly()`

## NoPlaceholderTests

*class* in `tests/Apodofos.Tests/NoPlaceholderTests.cs`

- `void SourceUrlPlaceholder_IsGoneFromSourceAndDocs()`
- `void RepositoryUrl_NeverUsesTheOldNameOrAPrivateRepo()`
- `void LegalTexts_HaveNoEmptyBracketPlaceholders(string file)`

## AnalysisTests

*class* in `tests/Apodofos.Tests/ParsingTests.cs`

- `void Synthetic19cCoversTheMajorFindingCategories()`
- `void Synthetic11gIsAnIdleDatabaseWithMediumAtMostFindings()`
- `void ResultIsComplete(string path)`
- `void SyntheticTextReportAnalyzes()`

## ExampleParsingTests

*class* in `tests/Apodofos.Tests/ParsingTests.cs`

- `void SyntheticHtmlHeaders()`
- `void TableIdsAreUnique()`
- `void SanitiserRemovesScriptsAndHandlers()`
- `void ExampleSanitisedHtmlHasNoScripts()`
- `void SyntheticTextReportParses()`
- `void InvalidContentIsRejected()`
- `void MissingFileThrows()`

## NumberParserTests

*class* in `tests/Apodofos.Tests/ParsingTests.cs`

- `void Parses(string text, double expected)`
- `void ReturnsNullForNonNumbers(string? text)`
- `void ParseOrZeroDefaults()`
- `void FirstNumberIn()`

## Samples

*class* in `tests/Apodofos.Tests/ParsingTests.cs`

- `static string Dir`
- `static IEnumerable<string> ExampleFiles(string pattern = "*.html")`
- `static string Syn11` — Synthetic, self-made reports (invented TESTDB11 / TESTDB19, host testhost01): always available.
- `static string Syn19`
- `static IEnumerable<string> AllHtml()` — Both synthetic reports plus every real example that is present.
- `static IEnumerable<object[]> AllHtmlData()`
- `static string Text`
- `static AwrReport Load(string path)`
- `static bool WebUiPresent`

## PrintReportTests

*class* in `tests/Apodofos.Tests/PrintReportTests.cs`

The printable report must be part of every dashboard and must be the only thing printed, whichever tab is open (the old print mode printed just the visible tab, so for example the KPI tiles were missing when Findings was open). The behaviour itself is verified in a real browser by tools/ui-qa/print.mjs; these tests pin the wiring.

- `void EveryDashboardCarriesTheReportBuilderItsStylesAndTheContainer()`
- `void PrintAndSavePdfButtonsBuildTheReportFirst()`
- `void TheReportPrintsTheProductNameAndTheTradeMarkNotice()`
- `void SavePdfIsADesktopButton()`
- `void TheReportBuilderNeverParsesReportTextAsHtml()`
- `void TheReportMakesNoExternalRequests()`

## Node

*record* in `tests/Apodofos.Tests/PrintedReportContentTests.cs`

- `(string Tag, string? Id, string? Href, string? Target, string? Rel)` — constructor

## PrintedReportContentTests

*class* in `tests/Apodofos.Tests/PrintedReportContentTests.cs`

What the print / PDF report actually says. report.js is run under Node.js (when installed, as in UiScriptSyntaxTests) against a minimal DOM stand-in, on the analyses of the synthetic reports: the consolidated documentation list with its anchors and links, and the application version.

- `static IEnumerable<object[]> Reports()`
- `static string BuildVersion()` — The version in Directory.Build.props: the only number the product may print about itself.
- `void EveryFindingAboveHealthyCitesDocumentation(string file)`
- `void TheReferenceListIsNumberedDeduplicatedAndLinkedBothWays(string file)`
- `void ThePrintedReportStatesTheBuildVersionAndNoOther(string file)`
- `void WhenTheApplicationAndTheEngineDifferBothAreShownAndNothingIsInvented()`
- `void TheDashboardTakesTheVersionFromTheHostOrThePayload()`
- `void TheDashboardListsTheReferencedDocumentationAndReachesItFromTheDocumentationTab()`

## Ref

*record* in `tests/Apodofos.Tests/PrintedReportContentTests.cs`

- `(int N, string Url, string? Href, string Title, string Book, List<string> Findings)` — constructor

## Rendered

*record* in `tests/Apodofos.Tests/PrintedReportContentTests.cs`

- `(List<Ref> Refs, List<Node> Nodes, string Text)` — constructor

## NullPlatform

*class* in `tests/Apodofos.Tests/ProductIdentityTests.cs` — extends or implements IHostPlatform

- `bool IsClosed`
- `string DataDirectory`
- `Task<string?> PickOpenFileAsync(string title, IReadOnlyList<FileFilter> filters)`
- `Task<string?> PickSaveFileAsync(string title, IReadOnlyList<FileFilter> filters, string suggestedName)`
- `Task SetClipboardAsync(string text)`
- `Task PrintAsync()`
- `Task<bool> PrintToPdfAsync(string path)`
- `Task OpenUrlAsync(string url)`
- `Task ShowMessageAsync(HostMessageKind kind, string text)`
- `void SetWindowTitle(string title)`
- `Task RunScriptAsync(string script)`
- `void SetBusy(bool on)`

## ProductIdentityTests

*class* in `tests/Apodofos.Tests/ProductIdentityTests.cs` — extends or implements IDisposable

Product identity ("Apodofos" is the brand, a product is "Apodofos <Tool>"), the one-time data migration to the per-product folder, and the guard that keeps the pending trade mark text intact through renames.

- `ProductIdentityTests()`
- `void Dispose()`
- `void ThisBuildCarriesItsEditionIdentityFromEditionProps()`
- `void EachProductAndEditionHasItsOwnDataFolderSoNothingIsShared()`
- `void VersionLineNamesTheEditionOnlyWhenTheNameDoesNot()`
- `void AssemblyMetadataFallsBackToTheCommunityReportAnalyzer()`
- `void WindowTitleAndDialogsUseTheProductName()`
- `void OldFlatSettingsMoveIntoTheProductFolderExactlyOnce()`
- `void AnotherProductsFolderInsideTheBrandFolderIsNeverTouched()`
- `void AnotherEditionStartsFreshAndLeavesTheOldSettingsAlone()`
- `void AnExistingNewFolderWithSettingsWinsAndOldFilesStayPut()`
- `void FoldersOfThePreRenameProductNamesAreAdoptedWhenThereIsNothingFlat()`
- `void MigrationNeverThrowsWhateverIsOnDisk()`
- `void TheAnalysisNamesTheProductThatProducedIt()`
- `void TheTradeMarkNoticeIsPresentWhereUsersAndReadersSeeIt()`
- `void TheBrandWordIsNeverMisspeltAndNeverCarriesTheRegisteredSign()`

## FakePostgresProvider

*class* in `tests/Apodofos.Tests/ProviderTests.cs` — extends or implements IReportProvider

- `string Id`
- `string DisplayName`
- `string Engine`
- `IReadOnlyList<string> FileExtensions`
- `bool CanHandle(string content, string? fileName)`
- `ProviderResult Analyze(string content, string sourceName)`

## ProviderTests

*class* in `tests/Apodofos.Tests/ProviderTests.cs`

- `void OracleProviderIsRegisteredByDefault()`
- `void AnalyzesSyntheticReportThroughRegistry()`
- `void UnknownContentGivesFriendlyError()`
- `void AdditionalProvidersPlugIn()`

## ReliabilityTests

*class* in `tests/Apodofos.Tests/ReliabilityTests.cs`

Regression tests for the trust defects found by the independent audit (all on synthetic fixtures).

- `void ImpossibleSharesAreNeverPrintedNorEscalatedAndAWarningLeadsTheReport()`
- `void DbCpuSlightlyAbove100PercentOfDbTimeIsARealReportValueNotAnImpossibleOne()`
- `void DbCpuUpTo150PercentOfDbTimeIsAccepted()`
- `void DbCpuFarAbove100PercentIsStillImpossible()`
- `void ImpossibleValuesDoNotEscalateSeverity()`
- `void BackgroundWaitsMakingWaitClassesExceed100PercentIsNotAnInconsistency()`
- `void ForegroundWaitClassesAbove100PercentStillFlagTheInconsistency()`
- `void WindowUnderFiveMinutesCapsSeverityAndShowsTheHealthAsNotReliable()`
- `void ANormalWindowKeepsAReliableGrade()`
- `void ATruncatedReportIsPoorWithAWarningAndNoGrade()`
- `void AMissingEndMarkerIsDetectedInEveryReportKind()`
- `void InconsistentHeadersGiveWarnings(string kind, string _)`
- `void TheLicenceHelperKnowsWhichSqlNeedsAPack(string sql, bool needs)`
- `void TuningAdvisorSqlGetsTheTuningPackCaveat()`
- `void NoEmittedSnippetNeedingAPackLacksTheCaveat()` — Every SQL snippet emitted for every fixture that touches AWR/ASH views or the advisors must carry the uniform caveat.
- `static string? FindUp(string name)`
- `void ACpuBoundUpdateIsNotGroupedUnderATinyRowLockWait()`
- `void AWaitBoundUpdateJoinsALargeRowLockWaitAndTheGroupImpactIsTheEvents()`
- `void FixFirstLabelsAlwaysMatchTheirExplanation()`
- `void NoReverseKeyOrHashDdlForIotKeysOrEbsSeededIndexes(string owner, string index)`
- `void ACustomIndexGetsOptionsWithConsistentPlaceholdersNotAMixOfRealNamesAndPlaceholders()`
- `void AshSeverityIsCappedWhenAverageActiveSessionsAreBelowTheCpuCount()`
- `void AshWindowUnderFiveMinutesCapsSeverityAndMarksTheHealthUnreliable()`
- `void PxNsqOnANearIdleSystemIsInfoWithCorrectAdvice()`
- `void ActiveSessionsAreNotDescribedAsCpuCapacity()`
- `void LogFileSyncNoteNeverSaysHealthyForAValueAboveTheLimit()`
- `void NoStaleClaimsAboutTheCurrentRelease()`
- `void TheOlderThan19cNoteIsNotAnIssueInCountsOrHealth()`
- `void AnEmptyInstanceNameIsNotPrintedAsEmptyParentheses()`
- `void ABlockerIsNotStatedAsIdleInItsTransactionWithoutTheEvidenceWording()`

## ReportEncodingTests

*class* in `tests/Apodofos.Tests/ReportEncodingTests.cs`

Reports from non-English databases are often Windows-1252 with no declared charset ("Exécution PL/SQL").

- `void Windows1252WithoutCharsetIsDecodedWithItsAccents()`
- `void ValidUtf8StaysUtf8()`
- `void Utf16WithBomIsDecoded()`
- `void ADeclaredCharsetIsHonouredWhenTheBytesAreNotUtf8()`
- `void EmptyAndPlainAsciiAreFine()`
- `void ALatin1ReportFileKeepsItsAccentsThroughTheWholePipeline()`

## ReportLoaderTests

*class* in `tests/Apodofos.Tests/ReportLoaderTests.cs`

- `void DetectsEachReportTypeFromContent(string file, string type, string id)`
- `void ForcedProviderOverridesDetection()`
- `void ForcedProviderIdIsCaseInsensitiveAndUnknownIdIsRejected()`
- `void UnsupportedFileGivesTheAgreedMessage()`
- `void MissingFileIsUnreadable()`
- `void PartialMessageUsesTheRightArticle()`
- `void FileOpenInAnotherProgramCanStillBeRead()`
- `void UiHasSingleOpenButtonAndAgreedTexts()`

## SqlInjectionTests

*class* in `tests/Apodofos.Tests/SqlInjectionTests.cs`

Names read from a report are untrusted: none of them may become executable text in the generated SQL.

- `void HostileNames_NeverBecomeExecutableSql()`
- `void OrdinaryNames_AreUsedUnchanged(string ev, string table, string type, string expected)`
- `void HostileSegmentName_IsReplacedByAVariableOrEscaped()`

## SqlSnippetTests

*class* in `tests/Apodofos.Tests/SqlSnippetTests.cs`

Static review of every SQL snippet the rules emit (no database needed): structural sanity, non-Oracle syntax, the ROWNUM-before-ORDER-BY trap, and version gating (FETCH FIRST and other 12c+ syntax must not appear for older releases).

- `static List<string> Lint(SqlSnippet s, int major)` — Problems of one snippet; empty when it passes.
- `void LinterCatchesKnownBadPatterns()`
- `void EverySqlSnippetPassesTheLint()`

## StandaloneProjectTests

*class* in `tests/Apodofos.Tests/StandaloneProjectTests.cs`

This repository is a project of its own: nothing in the code, the tools, the build or the tests refers to, copies from or passes anything to another product. Only the legal and privacy texts may say that another product exists.

- `void NothingRefersToAnotherProduct()`

## StatspackTests

*class* in `tests/Apodofos.Tests/StatspackTests.cs`

Statspack support: provider routing, parsing of the 10g-style and 19c-style synthetic layouts, shared and Statspack-specific rules.

- `static IEnumerable<object[]> Layouts()`
- `void StatspackProviderIsRegistered()`
- `void StatspackTextRoutesToStatspackProvider(string file)`
- `void AwrTextStillRoutesToAwrProvider()`
- `void Header10g()`
- `void Header19c()`
- `void KeyTablesAreRecognised(string file)`
- `void NumericValues10g()`
- `void SqlSectionsKeepHashValueModuleAndWrappedText()`
- `void HistogramHasBucketsAndFullEventNames()`
- `void Segments19c()`
- `void HtmlViewHasTableAnchorsAndIsEscaped()`
- `void ParserNeverThrowsOnDamagedInput()`
- `void AnalysisCompletesWithChartsAndNoRuleFailures(string file)`
- `void KpisAreFilled()`
- `void SharedRulesFireOnHotEventScenario10g()`
- `void SharedRulesFireOnRowLockScenario19c()`
- `void LegacyWaitNamesAreEnrichedNotDuplicated()`
- `void LegacyWaitDetailsMissingLowerConfidenceAndExplainWhatIsMissing()`
- `void IdleTopEventAndMissingSegmentsAreExplained()`
- `void LowSnapshotLevelIsDetectedWhenSqlSectionsAreMissing()`
- `void TimedStatisticsOffIsReported()`
- `void LowSqlCoverageIsFlagged()`
- `void EditionAndUsageGuidanceIsPresent(string file)`
- `void NoAwrOnlyViewsOrSqlAreSuggested(string file)`
- `void WaitTrendUsesStatsTables()`
- `void SqlFindingUsesHashValueHistory()`
- `void AshOnlyAdviceIsReplacedByStatspackAdvice()`
- `void AwrReportsAreUnaffectedByTheAdapter()`

## AwrOptions

*class* in `tests/Apodofos.Tests/Synthetic.cs`

- `string Instance`
- `string Release`
- `string BeginSnap`
- `string EndSnap`
- `string BeginTime`
- `string EndTime`
- `string ElapsedText`
- `string DbTimeText`
- `string CpuShare`
- `string SqlShare`
- `bool Truncate`

## NumStyle

*enum* in `tests/Apodofos.Tests/Synthetic.cs`

Number layouts the tests render a report in. Us is the original; every other layout must analyze identically.

- `Us`
- `German`
- `French`
- `FrenchNarrow`
- `Swiss`
- `Indian`
- `Spanish`

## Synthetic

*class* in `tests/Apodofos.Tests/Synthetic.cs`

Synthetic (self-made, no third-party content) reports and the helper that re-renders their numbers in another locale.

- `static readonly NumStyle[] Locales`
- `static string Localise(string content, NumStyle style)` — Re-renders every US-formatted number of a report ("1,234.5") in style; keeps digit groups only where the original had them, and keeps fixed-width text columns aligned by trading the spaces in front of the number for the width it gained.
- `static string ConvertToken(string tok, NumStyle style)`
- `static string IndianGroups(string digits)`
- `static string AwrHtml(Action<AwrOptions>? configure = null)` — A made-up 19c-style AWR HTML report in US number format (60 minute window, 4 CPUs, DB time 120 minutes, a lock-wait problem plus an I/O-bound statement). Pass options to change single facts for regression tests.

## LargeReportPerformanceCollection

*class* in `tests/Apodofos.Tests/TextFormatTests.cs`

## LargeTextReportPerformanceTests

*class* in `tests/Apodofos.Tests/TextFormatTests.cs`

- `void LargeTextReportParsesQuickly()`

## PerformanceSchedulingTests

*class* in `tests/Apodofos.Tests/TextFormatTests.cs`

- `void LargeReportTimingTestHasAnExclusiveCollection()`

## RealTextLayoutTests

*class* in `tests/Apodofos.Tests/TextFormatTests.cs`

- `void HeaderIsRead()`
- `void LoadProfileUsesTheHeadingOnTheTildeLine()`
- `void EfficiencyAndCacheGridsAreRead()`
- `void WaitTablesAreRead()`
- `void NoteLinesAndSqlTextDoNotBreakTables()`
- `void AnalysisWorksOnTextReport()`
- `void SqlModuleAndTextAreCaptured()`
- `void StackedTablespaceRowsAreJoined()`
- `void CacheSizesAndHostCpuAreRead()`
- `void GarbageNeverThrows(string text)`

## TextFormatTests

*class* in `tests/Apodofos.Tests/TextFormatTests.cs`

Round trip: real HTML report -> awrrpt-style text -> text parser -> analysis must agree with the HTML analysis.

- `static IEnumerable<object[]> Reports()`
- `void HeaderInfoSurvivesTextFormat(string path)`
- `void KeyTablesAreRecognised(string path)`
- `void FindingsMatchTheHtmlAnalysis(string path)`
- `void LoadProfileValuesAreExact(string path)`

## TextReportRenderer

*class* in `tests/Apodofos.Tests/TextReportRenderer.cs`

Renders parsed report tables in the layout of Oracle's awrrpt.sql text output (title, "~~~" underline for the summary sections, "->" notes, wrapped column headings, "----" rulers, left-aligned text and right-aligned numbers). Used to exercise the text parser with large, realistic reports derived from the real HTML samples.

- `static string Render(AwrReport report)`

## ThirdPartyAvailability

*class* in `tests/Apodofos.Tests/ThirdParty.cs`

- `static string? SkipReason(ThirdPartyNeed need)`

## ThirdPartyFactAttribute

*class* in `tests/Apodofos.Tests/ThirdParty.cs` — extends or implements FactAttribute

- `ThirdPartyFactAttribute(ThirdPartyNeed need = ThirdPartyNeed.LocalCorpus)`

## ThirdPartyNeed

*enum* in `tests/Apodofos.Tests/ThirdParty.cs`

Third-party Oracle sample reports (copyrighted by their owners) are git-ignored and never part of the repository, so a fresh clone does not have them. Tests that run over such local files use these attributes and are reported as skipped (with the reason) when the files are absent; on a maintainer machine that has them they run normally.

- `LocalCorpus`

## ThirdPartyTheoryAttribute

*class* in `tests/Apodofos.Tests/ThirdParty.cs` — extends or implements TheoryAttribute

- `ThirdPartyTheoryAttribute(ThirdPartyNeed need = ThirdPartyNeed.LocalCorpus)`

## TruthRuleTests

*class* in `tests/Apodofos.Tests/TruthRuleTests.cs`

The application says the truth: every recommendation answers its own finding, and every printed change can be checked and undone. These checks hold for every analysis, whatever the report.

- `static TheoryData<string> Reports()`
- `void Every_step_and_every_recommendation_answers_a_finding(string file)`
- `void The_plan_follows_when_a_finding_changes_or_goes()`
- `void Undo_advice_never_asks_for_a_longer_retention_that_does_not_help(string failures, string longest, bool raises, bool space)`
- `void A_memory_increase_is_larger_than_the_present_size()`
- `void Work_areas_larger_than_their_share_are_named_although_the_advisory_predicts_no_gain()`
- `void A_limit_is_answered_with_its_own_setting(string resource, bool processes)`
- `void The_proposed_number_of_processes_does_not_bring_the_finding_back(string peak, string limit, string expected, bool capped)`
- `void Oracles_own_statements_are_not_blamed_on_the_application()` — What Oracle runs for itself is never blamed on the application, and a statement of the application never hides behind it.
- `void Only_base_tables_of_the_dictionary_make_a_statement_Oracles_own(string text, bool own)`
- `void A_table_is_named_first_only_when_it_explains_the_waits(string onTable, string blockClass, bool named)` — 93 of 15,803 waits were on a table, the rest on the header of a data file that grew: the table is not the place to start.
- `void The_dictionary_a_nameless_object_and_a_tiny_share_are_no_place_to_start(string owner, string name, string share)`
- `void Every_change_in_the_knowledge_base_takes_its_values_from_the_database()`
- `void Printed_queries_use_only_columns_and_arguments_that_exist()`
- `void A_printed_script_runs_in_sqlplus_as_it_is()`
- `void Only_a_command_that_changes_something_gets_the_checks()`
- `void Plan_baselines_need_no_pack_and_only_what_reads_the_repository_is_labelled()`
- `static List<string> Violations(AnalysisResult analysis)` — What contradicts the rule in one analysis; empty when nothing does.

## TruthfulFindingsTests

*class* in `tests/Apodofos.Tests/TruthfulFindingsTests.cs`

Each test is a statement that would be wrong: the report is built so that the true cause is known, and the analysis must name it and must not claim anything else. All figures are invented.

- `void A_comment_in_a_script_shows_a_name_with_one_dot_and_the_statement_keeps_two()`
- `void TimeSpentQueuingForAProcessorIsNamedAlthoughNoWaitIsRecorded()`
- `void ASmallRestOfDbTimeIsNoQueue()`
- `void SamplesThatContradictTheQueueWin()`
- `void SlowCommitsAreReadFromTheBucketThatStartsAt32Milliseconds(string fast, string slow, bool expected)`
- `void ACheapStatementThatRunsVeryOftenIsAnsweredWithFewerRuns()`
- `void AStatementThatWaitsForALockGetsNoPlanAdvice()`
- `void LockAttemptsThatDoNotWaitDoNotNameTheObject(bool withSamples)`
- `void AQueryIsNotSaidToWaitForARowLock()`
- `void SlowRedoWritesProveSlowStorageOnlyWhenProcessorsWereFree(double sessions, bool contended)`
- `void AFullHintIsNamedAsTheCauseOfTheScan()`
- `void AProgramThatBuildsItsStatementsIsNotCalledACalculation()`
- `void WaitsForTheDictionaryCacheThatComeFromASequenceAreAnsweredWithTheSequence()`
- `void RedoLogsAreJudgedByTheRedoBetweenTwoSwitches()`
- `void OneSwitchInAShortPeriodIsNoRate()`
- `void AQuietDatabaseGetsNoAdviceAboutSecondsOfWork()`
- `void OneSeriousProblemIsEnoughForTheScore(Severity severity, int most)`
- `void ATemporaryFileIsNoHotDataFile()`
- `void BlockersOfAMutexHaveNoTransactionToShorten()`

## UiLayoutTests

*class* in `tests/Apodofos.Tests/UiLayoutTests.cs`

Cheap regression tests for UI layout / usability fixes. They assert on the embedded web assets (no browser needed); the browser-driven checks live in tools/ui-qa (see its README).

- `void SqlAndScriptTabsFillTheVisiblePanelSoScrollbarsAndPagerStayOnScreen()`
- `void SqlIdColumnStaysVisibleWhileScrollingSideways()`
- `void FindingsToolbarIsNotStickyOnShortWindows()`
- `void LongUnbrokenWordsWrapInsteadOfOverflowingThePanel()`
- `void TruncatedHeaderTextCarriesATooltip()`
- `void ClonedLogoGetsItsOwnIds()`
- `void IndexHtmlIdsAreUniqueAndEveryStaticLookupResolves()`
- `void ControlsMeetTheMinimumTargetSize()`
- `void ScrollbarCornerDoesNotShowAWhiteSquareInDarkTheme()`
- `void SeverityBadgeTextHasAaContrastOnItsTint(bool dark)`
- `void BodyTextAndAccentTextHaveAaContrast(bool dark)`
- `void UiNeverAssignsInnerHtml()`
- `void EveryInlineIconContextHasAnExplicitSize(string selector)`

## UiScriptSyntaxTests

*class* in `tests/Apodofos.Tests/UiScriptSyntaxTests.cs`

A syntax error in the embedded UI scripts leaves the whole page dead (no buttons, no start screen) while every C# test stays green. When Node.js is installed (GitHub runners have it) each script is parsed with node --check; without Node the test does nothing, so a machine without Node is never blocked.

- `void EmbeddedUiScriptsParse(string asset)`
- `static string? FindNode()`

## UploadStoreTests

*class* in `tests/Apodofos.Tests/UploadStoreTests.cs` — extends or implements IDisposable

The browser shell keeps a copy of a report only while it runs.

- `void Dispose()`
- `void Copies_are_deleted_when_the_shell_stops()`
- `void Copies_of_a_killed_shell_and_of_older_versions_are_deleted_at_the_next_start()`
- `void Copies_of_a_shell_that_still_runs_are_kept()`

## VerdictTests

*class* in `tests/Apodofos.Tests/VerdictTests.cs`

The score, the headline and the first step must agree with the findings: in both directions, and only as far as the report proves it. All figures are invented.

- `void TheMeasuredShareDecidesHowGoodTheGradeCanBe(double sessions, double share, string grade)`
- `void NothingIsConcludedFromLittleWorkOrFewSamples(double sessions, double samples)`
- `void ALargeShareOfAQuietPeriodIsSaidWithoutAlarm()`
- `void OnlyAProvenShareOfTimeCounts(bool isShare, bool medium, Confidence confidence, int score)`
- `void ABusyReportWithoutItsMainStatementsGetsNoGrade(double? captured, bool byGets)`
- `void AReportThatHidesNothingKeepsItsGoodGrade(double sessions, double? captured)`
- `void AProvenProblemKeepsItsGradeWhenTheStatementsAreMissing()`
- `void TheSummaryStartsWhereThePlanStarts()`

## WebView2NetworkTests

*class* in `tests/Apodofos.Tests/WebView2NetworkTests.cs`

The desktop shell starts the WebView2 runtime so that it has nothing to fetch. These tests pin the configuration; that it really keeps the runtime silent is measured with a network log on Windows, which a unit test cannot do.

- `void TheRuntimeIsStartedWithTheSwitch(string expected)`
- `void NothingThatOpensTheRuntimeUpIsPassed(string forbidden)`
- `void FeaturesAreDisabledInOneSwitchOnly()`
- `void TheDesktopShellAppliesThemAndKeepsCrashAndReputationDataLocal()`
