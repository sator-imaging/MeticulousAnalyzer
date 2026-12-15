# Changelog

## [5.3.0-rc.28](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.28) (2026-12-15)

### 🚀 Features
* feat: allow SMA7020 for small methods by [@sator-imaging](https://github.com/sator-imaging) in [#840](https://github.com/sator-imaging/MeticulousAnalyzer/pull/840)
* feat: allow discard assignments in early-exit blocks by [@sator-imaging](https://github.com/sator-imaging) in [#836](https://github.com/sator-imaging/MeticulousAnalyzer/pull/836)
### 📚 Other Changes
* chore: require .Test in test assembly names by [@sator-imaging](https://github.com/sator-imaging) in [#833](https://github.com/sator-imaging/MeticulousAnalyzer/pull/833)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.27...v5.3.0-rc.28


## [5.3.0-rc.27](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.27) (2026-12-09)

### ✨ Bug Fixes
* fix: disable persisted credentials in checkout by [@sator-imaging](https://github.com/sator-imaging) in [#814](https://github.com/sator-imaging/MeticulousAnalyzer/pull/814)
### 📚 Other Changes
* optimize: node traversal by [@sator-imaging](https://github.com/sator-imaging) in [#830](https://github.com/sator-imaging/MeticulousAnalyzer/pull/830)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.26...v5.3.0-rc.27


## [5.3.0-rc.26](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.26) (2026-12-06)

### 🚀 Features
* fix: DisposableAnalyzer SMA0040 return-statement suppression by [@sator-imaging](https://github.com/sator-imaging) in [#822](https://github.com/sator-imaging/MeticulousAnalyzer/pull/822)
* feat: improve TaskAnalyzer SMA0070/0071 CFG analysis by [@sator-imaging](https://github.com/sator-imaging) in [#825](https://github.com/sator-imaging/MeticulousAnalyzer/pull/825)
### ✨ Bug Fixes
* fix: improve DisposableAnalyzer SMA0040 CFG handling by [@sator-imaging](https://github.com/sator-imaging) in [#826](https://github.com/sator-imaging/MeticulousAnalyzer/pull/826)
* fix: prevent repeated TaskAnalyzer SMA0070 assignments by [@sator-imaging](https://github.com/sator-imaging) in [#827](https://github.com/sator-imaging/MeticulousAnalyzer/pull/827)
### 📚 Other Changes
* refactor: extract discard comment checks from DisposableAnalyzer and TaskAnalyzer (SMA0040, SMA0070) by [@sator-imaging](https://github.com/sator-imaging) in [#823](https://github.com/sator-imaging/MeticulousAnalyzer/pull/823)
* refactor: remove discard flag from comment suppression (SMA0040, SMA0070) by [@sator-imaging](https://github.com/sator-imaging) in [#824](https://github.com/sator-imaging/MeticulousAnalyzer/pull/824)
* test: add SMA0040 loop-local CFG coverage by [@sator-imaging](https://github.com/sator-imaging) in [#828](https://github.com/sator-imaging/MeticulousAnalyzer/pull/828)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.25...v5.3.0-rc.26


## [5.3.0-rc.25](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.25) (2026-12-02)

### 🚀 Features
* feat: extend SMA0024 EnumAnalyzer and SMA7002 LambdaAnalyzer suppression scope by [@sator-imaging](https://github.com/sator-imaging) in [#818](https://github.com/sator-imaging/MeticulousAnalyzer/pull/818)
* feat: extend SMA0040 DisposableAnalyzer suppression scope by [@sator-imaging](https://github.com/sator-imaging) in [#819](https://github.com/sator-imaging/MeticulousAnalyzer/pull/819)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.24...v5.3.0-rc.25


## [5.3.0-rc.24](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.24) (2026-12-02)

### 🚀 Features
* fix(StructAnalyzer): SMA0032 allow return suppression comment by [@sator-imaging](https://github.com/sator-imaging) in [#810](https://github.com/sator-imaging/MeticulousAnalyzer/pull/810)
* feat(SMA8021): exempt single-letter i and j comparisons by [@sator-imaging](https://github.com/sator-imaging) in [#811](https://github.com/sator-imaging/MeticulousAnalyzer/pull/811)
### ✨ Bug Fixes
* fix(SMA7050 LinqOperationCodeFixProvider): shorten MethodImpl attributes by [@sator-imaging](https://github.com/sator-imaging) in [#805](https://github.com/sator-imaging/MeticulousAnalyzer/pull/805)
* fix(ArgumentAnalyzer): exempt ConfigureAwait arguments (SMA8000) by [@sator-imaging](https://github.com/sator-imaging) in [#807](https://github.com/sator-imaging/MeticulousAnalyzer/pull/807)
### 📚 Other Changes
* build: remove property requirement by [@sator-imaging](https://github.com/sator-imaging) in [#808](https://github.com/sator-imaging/MeticulousAnalyzer/pull/808)
* build: chore by [@sator-imaging](https://github.com/sator-imaging) in [#809](https://github.com/sator-imaging/MeticulousAnalyzer/pull/809)
* chore: reduce artifact retention to one day by [@sator-imaging](https://github.com/sator-imaging) in [#813](https://github.com/sator-imaging/MeticulousAnalyzer/pull/813)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.23...v5.3.0-rc.24


## [5.3.0-rc.23](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.23) (2026-11-23)

### ✨ Bug Fixes
* fix(InternalNamespaceAccessAnalyzer): SMA0080 ignore build.cs references by [@sator-imaging](https://github.com/sator-imaging) in [#802](https://github.com/sator-imaging/MeticulousAnalyzer/pull/802)
* fix(analyzer): tighten SMA8030 empty label handling by [@sator-imaging](https://github.com/sator-imaging) in [#801](https://github.com/sator-imaging/MeticulousAnalyzer/pull/801)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.22...v5.3.0-rc.23


## [5.3.0-rc.22](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.22) (2026-11-23)

### ✨ Bug Fixes
* fix(InternalNamespaceAccessAnalyzer/SMA0080): suppress diagnostics from generated code by [@sator-imaging](https://github.com/sator-imaging) in [#795](https://github.com/sator-imaging/MeticulousAnalyzer/pull/795)
* fix(MidFlowBranchAnalyzer): allow branchless nested if directives (SMA8030) by [@sator-imaging](https://github.com/sator-imaging) in [#793](https://github.com/sator-imaging/MeticulousAnalyzer/pull/793)
* fix(LinqOperation SMA7050): ignore fully qualified LINQ calls by [@sator-imaging](https://github.com/sator-imaging) in [#794](https://github.com/sator-imaging/MeticulousAnalyzer/pull/794)
* fix(MidFlowBranch/SMA8030): ignore labeled statements in early-exit detection by [@sator-imaging](https://github.com/sator-imaging) in [#798](https://github.com/sator-imaging/MeticulousAnalyzer/pull/798)
### 📖 Documentation
* docs(LinqOperationCodeFixProvider/SMA7050): update LINQ portal header by [@sator-imaging](https://github.com/sator-imaging) in [#792](https://github.com/sator-imaging/MeticulousAnalyzer/pull/792)
### 📚 Other Changes
* refactor(ReadOnlyVariableAnalyzer/SMA0060-SMA0064): remove redundant descriptor helper by [@sator-imaging](https://github.com/sator-imaging) in [#796](https://github.com/sator-imaging/MeticulousAnalyzer/pull/796)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.21...v5.3.0-rc.22


## [5.3.0-rc.21](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.21) (2026-11-17)

### 🚀 Features
* feat(SMA7050): add inheritdoc to LinqOperation forwarders by [@sator-imaging](https://github.com/sator-imaging) with [@Copilot](https://github.com/Copilot) in [#784](https://github.com/sator-imaging/MeticulousAnalyzer/pull/784)
### ✨ Bug Fixes
* fix(SMA7050-LinqCodeFix): method signature generation by [@sator-imaging](https://github.com/sator-imaging) in [#787](https://github.com/sator-imaging/MeticulousAnalyzer/pull/787)
* fix(SMA7050-LinqOperation): group LinqPortal overloads by [@sator-imaging](https://github.com/sator-imaging) with [@Copilot](https://github.com/Copilot) in [#788](https://github.com/sator-imaging/MeticulousAnalyzer/pull/788)
* fix(SMA7050-LinqOperation): preserve generic type inference by [@sator-imaging](https://github.com/sator-imaging) with [@Copilot](https://github.com/Copilot) in [#789](https://github.com/sator-imaging/MeticulousAnalyzer/pull/789)
### 📖 Documentation
* docs: linq codefix by [@sator-imaging](https://github.com/sator-imaging) in [#785](https://github.com/sator-imaging/MeticulousAnalyzer/pull/785)
### 📚 Other Changes
* refactor: optimize StringBuilder and LinqOp Codefix by [@sator-imaging](https://github.com/sator-imaging) in [#783](https://github.com/sator-imaging/MeticulousAnalyzer/pull/783)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.20...v5.3.0-rc.21


## [5.3.0-rc.20](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.20) (2026-11-15)

### 🚀 Features
* Implement `LinqPortal` CodeFixProvider for `SMA7050` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#752](https://github.com/sator-imaging/MeticulousAnalyzer/pull/752)
### ✨ Bug Fixes
* fix(SMA7050-LinqOperation): use top-level namespace and group overloads by [@sator-imaging](https://github.com/sator-imaging) with [@Copilot](https://github.com/Copilot) in [#777](https://github.com/sator-imaging/MeticulousAnalyzer/pull/777)
* fix(SMA7050-LinqOperation): require exact portal filename by [@sator-imaging](https://github.com/sator-imaging) with [@Copilot](https://github.com/Copilot) in [#778](https://github.com/sator-imaging/MeticulousAnalyzer/pull/778)
* fix(SMA7050-LinqOperation): support method references by [@sator-imaging](https://github.com/sator-imaging) with [@Copilot](https://github.com/Copilot) in [#779](https://github.com/sator-imaging/MeticulousAnalyzer/pull/779)
* fix(SMA7050-LinqOperation): preserve Enumerable alias by [@sator-imaging](https://github.com/sator-imaging) with [@Copilot](https://github.com/Copilot) in [#780](https://github.com/sator-imaging/MeticulousAnalyzer/pull/780)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.19...v5.3.0-rc.20


## [5.3.0-rc.19](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.19) (2026-11-14)

### 📣 Breaking Changes ⚠
* feat(DebugAssertAnalyzer)!: SMA8003 allow assertions inside lambdas by [@sator-imaging](https://github.com/sator-imaging) with [@Copilot](https://github.com/Copilot) in [#775](https://github.com/sator-imaging/MeticulousAnalyzer/pull/775)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.18...v5.3.0-rc.19


## [5.3.0-rc.18](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.18) (2026-11-14)

### 🚀 Features
* feat(MidFlowBranch): `SMA8030` ignores early exiting methods at method/loop root level by [@sator-imaging](https://github.com/sator-imaging) in [#772](https://github.com/sator-imaging/MeticulousAnalyzer/pull/772)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.17...v5.3.0-rc.18


## [5.3.0-rc.17](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.17) (2026-11-14)

### 📣 Breaking Changes ⚠
* feat(catch-analyzer)!: colon not required by [@sator-imaging](https://github.com/sator-imaging) in [#767](https://github.com/sator-imaging/MeticulousAnalyzer/pull/767)
### 🚀 Features
* feat(analyzer): Linq `SMA7050` skips test projects and MidFlowBranch `SMA8030` ignores assert method calls by [@sator-imaging](https://github.com/sator-imaging) with [@Copilot](https://github.com/Copilot) in [#769](https://github.com/sator-imaging/MeticulousAnalyzer/pull/769)
### 📚 Other Changes
* Add SMA8021 prefix test coverage by [@sator-imaging](https://github.com/sator-imaging) with [@Copilot](https://github.com/Copilot) in [#768](https://github.com/sator-imaging/MeticulousAnalyzer/pull/768)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.16...v5.3.0-rc.17


## [5.3.0-rc.16](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.16) (2026-11-13)

### 🚀 Features
* Support enum suppression comments on reassigned interpolated strings by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#758](https://github.com/sator-imaging/MeticulousAnalyzer/pull/758)
### 📖 Documentation
* Add FQN alternative solution to SMA7050 documentation by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#763](https://github.com/sator-imaging/MeticulousAnalyzer/pull/763)
### 📚 Other Changes
* Sync README documentation across en, ja, and zh-CN by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#757](https://github.com/sator-imaging/MeticulousAnalyzer/pull/757)
* Increase test coverage for target analyzers by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#760](https://github.com/sator-imaging/MeticulousAnalyzer/pull/760)
* test: increase LiteralBranchAnalyzer test coverage by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#764](https://github.com/sator-imaging/MeticulousAnalyzer/pull/764)
* Allow `^num`, `Code`, and `^len` in `SMA8021` zero comparison by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#762](https://github.com/sator-imaging/MeticulousAnalyzer/pull/762)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.15...v5.3.0-rc.16


## [5.3.0-rc.15](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.15) (2026-11-10)

### 📣 Breaking Changes ⚠
* Update Core helper for EnumAnalyzer suppression comment by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#751](https://github.com/sator-imaging/MeticulousAnalyzer/pull/751)
* Ignore assemblies which name containing `Test` in DebugAssertAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#753](https://github.com/sator-imaging/MeticulousAnalyzer/pull/753)
### 📖 Documentation
* docs: diagnositc messages by [@sator-imaging](https://github.com/sator-imaging) in [#754](https://github.com/sator-imaging/MeticulousAnalyzer/pull/754)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.14...v5.3.0-rc.15


## [5.3.0-rc.14](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.14) (2026-11-09)

### 📣 Breaking Changes ⚠
* Exempt last if statement at loop or method root from `SMA8031` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#746](https://github.com/sator-imaging/MeticulousAnalyzer/pull/746)
### 🚀 Features
* Add Threshold to `SMA8021` allow list by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#745](https://github.com/sator-imaging/MeticulousAnalyzer/pull/745)
### ✨ Bug Fixes
* Support conditional method invocation in `SMA8031` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#744](https://github.com/sator-imaging/MeticulousAnalyzer/pull/744)
### 📚 Other Changes
* Fix SMA8031 conditional access test by [@sator-imaging](https://github.com/sator-imaging) with [@Copilot](https://github.com/Copilot) in [#748](https://github.com/sator-imaging/MeticulousAnalyzer/pull/748)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.13...v5.3.0-rc.14


## [5.3.0-rc.13](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.13) (2026-11-08)

### 🚀 Features
* Support suppression comment with reason for SMA0044 and SMA0045 by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#736](https://github.com/sator-imaging/MeticulousAnalyzer/pull/736)
### ✨ Bug Fixes
* fix(shebang): report location by [@sator-imaging](https://github.com/sator-imaging) in [#740](https://github.com/sator-imaging/MeticulousAnalyzer/pull/740)
### 📚 Other Changes
* Do not report SMA8004 if method takes only 1 argument by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#735](https://github.com/sator-imaging/MeticulousAnalyzer/pull/735)
* Update suppression comment detection for boxing, and early exit by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#741](https://github.com/sator-imaging/MeticulousAnalyzer/pull/741)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.12...v5.3.0-rc.13


## [5.3.0-rc.12](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.12) (2026-11-07)

### 🚀 Features
* Exempt System.Text.RegularExpressions in ArgumentAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#737](https://github.com/sator-imaging/MeticulousAnalyzer/pull/737)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.11...v5.3.0-rc.12


## [5.3.0-rc.11](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.11) (2026-11-07)

### 📣 Breaking Changes ⚠
* Allow suppression comment for catch-all and add catch with when tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#711](https://github.com/sator-imaging/MeticulousAnalyzer/pull/711)
* Update `SMA8004`: Do not report when argument name exists in passed argument by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#729](https://github.com/sator-imaging/MeticulousAnalyzer/pull/729)
### 🚀 Features
* Exempt methods in Interlocked from `SMA8000` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#728](https://github.com/sator-imaging/MeticulousAnalyzer/pull/728)
* Allow debug assert for nullable context safeguard by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#713](https://github.com/sator-imaging/MeticulousAnalyzer/pull/713)
* Add LINQ import analyzer (`SMA7050`) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#731](https://github.com/sator-imaging/MeticulousAnalyzer/pull/731)
### ✨ Bug Fixes
* Fix `SMA8000` reporting converted string literals as first argument by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#730](https://github.com/sator-imaging/MeticulousAnalyzer/pull/730)
### 📚 Other Changes
* Use WellKnownMemberNames in analyzers by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#712](https://github.com/sator-imaging/MeticulousAnalyzer/pull/712)
* Allow System.Diagnostics.CodeAnalysis in `SMA8000` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#732](https://github.com/sator-imaging/MeticulousAnalyzer/pull/732)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.10...v5.3.0-rc.11


## [5.3.0-rc.10](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.10) (2026-11-07)

### 🚀 Features
* Support AdditionalFiles in ShebangAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#724](https://github.com/sator-imaging/MeticulousAnalyzer/pull/724)
### 📚 Other Changes
* refactor: shebang analyzer by [@sator-imaging](https://github.com/sator-imaging) in [#725](https://github.com/sator-imaging/MeticulousAnalyzer/pull/725)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.9...v5.3.0-rc.10


## [5.3.0-rc.9](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.9) (2026-11-06)

### ✨ Bug Fixes
* Allow blank lines after shebang in FileHeaderComment by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#721](https://github.com/sator-imaging/MeticulousAnalyzer/pull/721)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.8...v5.3.0-rc.9


## [5.3.0-rc.8](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.8) (2026-11-06)

### ✨ Bug Fixes
* Allow shebang at beginning of file in FileHeaderCommentAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#718](https://github.com/sator-imaging/MeticulousAnalyzer/pull/718)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.7...v5.3.0-rc.8


## [5.3.0-rc.7](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.7) (2026-11-05)

### 🚀 Features
* Implement `SMA0051` Missing Shebang Analyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#715](https://github.com/sator-imaging/MeticulousAnalyzer/pull/715)
### 📖 Documentation
* Update SMA8030 message format by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#709](https://github.com/sator-imaging/MeticulousAnalyzer/pull/709)
* Update MidFlow analyzer message SMA8031 by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#710](https://github.com/sator-imaging/MeticulousAnalyzer/pull/710)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.6...v5.3.0-rc.7


## [5.3.0-rc.6](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.6) (2026-09-28)

### 📚 Other Changes
* Refactor collection instantiations to use delayed initialization by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#633](https://github.com/sator-imaging/MeticulousAnalyzer/pull/633)
* Update MidFlowAnalyzer (SMA8030) message format by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#706](https://github.com/sator-imaging/MeticulousAnalyzer/pull/706)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.5...v5.3.0-rc.6


## [5.3.0-rc.5](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.5) (2026-09-21)

### 🚀 Features
* feat: regex generator helper by [@sator-imaging](https://github.com/sator-imaging) in [#688](https://github.com/sator-imaging/MeticulousAnalyzer/pull/688)
* Add exemption names `width`, `height`, `depth`, `size`, `capacity` to literal branch zero by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#689](https://github.com/sator-imaging/MeticulousAnalyzer/pull/689)
### ✨ Bug Fixes
* Fix `SMA7001` code fix for parenthesized static method references and `in`, `ref`, `out` modifiers by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#675](https://github.com/sator-imaging/MeticulousAnalyzer/pull/675)
* Fix `SMA7001` to allow instance delegate assignments to non-static targets by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#686](https://github.com/sator-imaging/MeticulousAnalyzer/pull/686)
* Disable CheckForOverflowUnderflow for RegexGen.g.cs by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#693](https://github.com/sator-imaging/MeticulousAnalyzer/pull/693)
* Wrap generated regex methods in unchecked blocks by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#696](https://github.com/sator-imaging/MeticulousAnalyzer/pull/696)
### 📚 Other Changes
* revert: #616 by [@sator-imaging](https://github.com/sator-imaging) in [#690](https://github.com/sator-imaging/MeticulousAnalyzer/pull/690)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.4...v5.3.0-rc.5


## [5.3.0-rc.4](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.4) (2026-09-20)

### 🚀 Features
* Allow "GC.SuppressFinalize" in `DisposableAnalyzer` cast analysis by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#682](https://github.com/sator-imaging/MeticulousAnalyzer/pull/682)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.3...v5.3.0-rc.4


## [5.3.0-rc.3](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.3) (2026-09-20)

### 🚀 Features
* perf: update IsMatchingMemberName benchmark with random strings by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#663](https://github.com/sator-imaging/MeticulousAnalyzer/pull/663)
* perf: Use mixed search in IsMatchingMemberName based on string length by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#667](https://github.com/sator-imaging/MeticulousAnalyzer/pull/667)
* Allow incomplete if statements in last try statement block by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#655](https://github.com/sator-imaging/MeticulousAnalyzer/pull/655)
* perf: introduce accurate length based checks in IsMatchingMemberName_Mixed benchmark by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#668](https://github.com/sator-imaging/MeticulousAnalyzer/pull/668)
* Add `SMA0046` diagnostic for cast from disposable to non-disposable by [@sator-imaging](https://github.com/sator-imaging) in [#680](https://github.com/sator-imaging/MeticulousAnalyzer/pull/680)
### ✨ Bug Fixes
* Fix "Throw" method calls in `MidFlowBranch` analyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#662](https://github.com/sator-imaging/MeticulousAnalyzer/pull/662)
* Fix SMA0020 false positive on assigning null or default to nullable enum types by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#673](https://github.com/sator-imaging/MeticulousAnalyzer/pull/673)
* Fix SMA7001: allow null and default operations on delegate types by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#672](https://github.com/sator-imaging/MeticulousAnalyzer/pull/672)
### 📚 Other Changes
* Cache predicate as local variable in Linq_Where Enumerator by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#678](https://github.com/sator-imaging/MeticulousAnalyzer/pull/678)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.2...v5.3.0-rc.3


## [5.3.0-rc.2](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.2) (2026-09-10)

### 🚀 Features
* Support locals/params for `SMA8021` zero exemption and update docs by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#646](https://github.com/sator-imaging/MeticulousAnalyzer/pull/646)
* perf: Use compiled static Regex for IsMatchingMemberName in `LiteralBranchAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#652](https://github.com/sator-imaging/MeticulousAnalyzer/pull/652)
* Allow static method calls starting with "Throw" in `MidFlowBranch` analyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#658](https://github.com/sator-imaging/MeticulousAnalyzer/pull/658)
### ✨ Bug Fixes
* fix: `DisposableAnalyzer` arrow return for delegates/lambdas by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#654](https://github.com/sator-imaging/MeticulousAnalyzer/pull/654)
* fix: Non-local exit in loop allowance to method root block only by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#653](https://github.com/sator-imaging/MeticulousAnalyzer/pull/653)
### 📚 Other Changes
* Update SMA0097 documentation in README files by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#647](https://github.com/sator-imaging/MeticulousAnalyzer/pull/647)
* Optimize IsSystemPrimitiveNumber in ExplicitNumberDeclarationAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#648](https://github.com/sator-imaging/MeticulousAnalyzer/pull/648)
* Add IsMatchingMemberName IndexOf vs compiled Regex benchmarks by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#651](https://github.com/sator-imaging/MeticulousAnalyzer/pull/651)
* Eliminate GetTypeByMetadataName by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#659](https://github.com/sator-imaging/MeticulousAnalyzer/pull/659)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.3.0-rc.1...v5.3.0-rc.2


## [5.3.0-rc.1](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.3.0-rc.1) (2026-09-09)

### 🚀 Features
* Allow non-local exit in loop when loop is last statement in method/loop root block by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#642](https://github.com/sator-imaging/MeticulousAnalyzer/pull/642)
### 📖 Documentation
* Replace newlines with spaces in DocsGen messageFormat by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#639](https://github.com/sator-imaging/MeticulousAnalyzer/pull/639)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.2.1...v5.3.0-rc.1


## [5.2.1](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.2.1) (2026-09-07)

### ✨ Bug Fixes
* Fix `SMA8030` misdetection on consecutive early exit if statements by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#635](https://github.com/sator-imaging/MeticulousAnalyzer/pull/635)
### 📚 Other Changes
* Add nested if unit tests for MidFlowBranch analyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#636](https://github.com/sator-imaging/MeticulousAnalyzer/pull/636)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.2.0...v5.2.1


## [5.2.0](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.2.0) (2026-09-07)

### 🚀 Features
* Add `MidFlowBranchAnalyzer` (SMA8030) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#530](https://github.com/sator-imaging/MeticulousAnalyzer/pull/530)
* Add support for `continue` statements to `MidFlowBranchAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#534](https://github.com/sator-imaging/MeticulousAnalyzer/pull/534)
* Implement `MoveOnly` struct analyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#529](https://github.com/sator-imaging/MeticulousAnalyzer/pull/529)
* Add `SMA0094` diagnostic to prevent casting `MoveOnly` types without `Move()` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#541](https://github.com/sator-imaging/MeticulousAnalyzer/pull/541)
* Exempt `0` comparisons in loop conditions in `LiteralBranchAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#546](https://github.com/sator-imaging/MeticulousAnalyzer/pull/546)
* Add `SMA0095` diagnostic to disallow MoveOnly struct lambda captures by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#549](https://github.com/sator-imaging/MeticulousAnalyzer/pull/549)
* Exempt `0` for member access containing `*Count*`, `*Length*`, or `*IndexOf*` in `LiteralBranchAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#547](https://github.com/sator-imaging/MeticulousAnalyzer/pull/547)
* Add support for `NoCopy` attribute in `MoveOnlyAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#550](https://github.com/sator-imaging/MeticulousAnalyzer/pull/550)
* Add `SMA8004` analyzer for omittable arguments by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#553](https://github.com/sator-imaging/MeticulousAnalyzer/pull/553)
* Restrict MoveOnly out parameter declarations and value returns by [@sator-imaging](https://github.com/sator-imaging) in [#556](https://github.com/sator-imaging/MeticulousAnalyzer/pull/556)
* Update `MidFlowBranch` analyzer main flow detection logic by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#559](https://github.com/sator-imaging/MeticulousAnalyzer/pull/559)
* Add `SMA8004` System namespace and CancellationToken exemption by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#560](https://github.com/sator-imaging/MeticulousAnalyzer/pull/560)
* Exempt 0 pattern match comparisons for `Length`, `Count`, `IndexOf` (SMA8021) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#561](https://github.com/sator-imaging/MeticulousAnalyzer/pull/561)
* Add `break` and `goto` support to `MidFlowBranchAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#567](https://github.com/sator-imaging/MeticulousAnalyzer/pull/567)
* Exempt `Add`, `Remove`, and `Search` member names in `LiteralBranchAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#578](https://github.com/sator-imaging/MeticulousAnalyzer/pull/578)
* Add exemption member names from `Interlocked` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#586](https://github.com/sator-imaging/MeticulousAnalyzer/pull/586)
* Add `SMA8031`: State Change in Early Return by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#584](https://github.com/sator-imaging/MeticulousAnalyzer/pull/584)
* Exempt repeated local declaration before first if statement by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#588](https://github.com/sator-imaging/MeticulousAnalyzer/pull/588)
* Add suppression comment support to `MidFlowBranch` analyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#589](https://github.com/sator-imaging/MeticulousAnalyzer/pull/589)
* feat: Allow up to 1 method call on early exit in `SMA8031` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#598](https://github.com/sator-imaging/MeticulousAnalyzer/pull/598)
* Update `MidFlowBranch` analyzer implementation and docs by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#599](https://github.com/sator-imaging/MeticulousAnalyzer/pull/599)
* Add `SMA8032` warning diagnostic for return in loops by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#615](https://github.com/sator-imaging/MeticulousAnalyzer/pull/615)
* Exempt last if statement at method or loop root level from completeness check (`MidFlowBranchAnalyzer`) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#618](https://github.com/sator-imaging/MeticulousAnalyzer/pull/618)
* Update `SMA8032` non-local exit exemption for loop-terminal `return`s / `throw`s by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#626](https://github.com/sator-imaging/MeticulousAnalyzer/pull/626)
### ✨ Bug Fixes
* fix: `SMA8030` false positive for break/continue in nested loops by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#576](https://github.com/sator-imaging/MeticulousAnalyzer/pull/576)
* Update `MidFlowBranchAnalyzer` to mark main flow when if statement has else clause by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#594](https://github.com/sator-imaging/MeticulousAnalyzer/pull/594)
* Remove redundant HasEarlyExitMarker check in `MidFlowBranchAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#602](https://github.com/sator-imaging/MeticulousAnalyzer/pull/602)
* Support file-scoped namespaces in `FlakyInitializationAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#611](https://github.com/sator-imaging/MeticulousAnalyzer/pull/611)
* fix(analyzer): report `SMA7010` / `SMA7011` location on var or type syntax by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#616](https://github.com/sator-imaging/MeticulousAnalyzer/pull/616)
* Fix diagnostic report failures due to null location checks by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#623](https://github.com/sator-imaging/MeticulousAnalyzer/pull/623)
### 📖 Documentation
* Update MoveOnly string resources and RULES.md by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#562](https://github.com/sator-imaging/MeticulousAnalyzer/pull/562)
* docs: update MidFlowBranch documentation in READMEs (en/ja/zh) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#605](https://github.com/sator-imaging/MeticulousAnalyzer/pull/605)
* docs: update for AI agents by [@sator-imaging](https://github.com/sator-imaging) in [#607](https://github.com/sator-imaging/MeticulousAnalyzer/pull/607)
* Merge tuple declarations into local variable declarations in READMEs by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#614](https://github.com/sator-imaging/MeticulousAnalyzer/pull/614)
* docs: chore by [@sator-imaging](https://github.com/sator-imaging) in [#617](https://github.com/sator-imaging/MeticulousAnalyzer/pull/617)
* docs: Reflect changes to MidFlowBranch analyzer in README files by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#622](https://github.com/sator-imaging/MeticulousAnalyzer/pull/622)
* Update MidFlowBranchAnalyzer section in README (en/ja/zh) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#629](https://github.com/sator-imaging/MeticulousAnalyzer/pull/629)
### 📚 Other Changes
* refactor: rename to MidFlowBranchAnalyzer by [@sator-imaging](https://github.com/sator-imaging) in [#531](https://github.com/sator-imaging/MeticulousAnalyzer/pull/531)
* Add unit tests for MidFlowBranchAnalyzer (SMA8030) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#536](https://github.com/sator-imaging/MeticulousAnalyzer/pull/536)
* Add MoveOnlyStructAnalyzer unit tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#539](https://github.com/sator-imaging/MeticulousAnalyzer/pull/539)
* Add MoveOnlyAnalyzer test for public Move() method by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#540](https://github.com/sator-imaging/MeticulousAnalyzer/pull/540)
* Update diagnostic categories to Core.CategoryPrefix + nameof(analyzerClassName) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#542](https://github.com/sator-imaging/MeticulousAnalyzer/pull/542)
* Add tests for MoveOnlyAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#548](https://github.com/sator-imaging/MeticulousAnalyzer/pull/548)
* Add ref-returning MoveOnly struct and ref local unit tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#552](https://github.com/sator-imaging/MeticulousAnalyzer/pull/552)
* Update README documentation for Literal Branch and MoveOnly analyzers by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#554](https://github.com/sator-imaging/MeticulousAnalyzer/pull/554)
* Enforce explicit StringComparison for string containment checks by [@sator-imaging](https://github.com/sator-imaging) in [#555](https://github.com/sator-imaging/MeticulousAnalyzer/pull/555)
* Add tests for generic parameters with in/ref modifiers in `MoveOnlyAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#564](https://github.com/sator-imaging/MeticulousAnalyzer/pull/564)
* Add unit tests for MidFlowBranchAnalyzer (SMA8030) exit variants by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#565](https://github.com/sator-imaging/MeticulousAnalyzer/pull/565)
* Add MoveOnly analyzer tests and update README docs by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#563](https://github.com/sator-imaging/MeticulousAnalyzer/pull/563)
* Centralize detection logic of Task-like type symbol in Core.cs by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#566](https://github.com/sator-imaging/MeticulousAnalyzer/pull/566)
* Add compliant unit tests for MidFlowBranchAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#568](https://github.com/sator-imaging/MeticulousAnalyzer/pull/568)
* Add unit tests for property subpatterns and yield break by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#572](https://github.com/sator-imaging/MeticulousAnalyzer/pull/572)
* Centralize unwrapping conversionOperation by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#571](https://github.com/sator-imaging/MeticulousAnalyzer/pull/571)
* test: increase coverage for OmittableArgumentAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#579](https://github.com/sator-imaging/MeticulousAnalyzer/pull/579)
* Centralize unwrapping operations and syntax in Core.cs by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#575](https://github.com/sator-imaging/MeticulousAnalyzer/pull/575)
* Add unit tests for incomplete if statements in MidFlowBranch analyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#583](https://github.com/sator-imaging/MeticulousAnalyzer/pull/583)
* Add record struct test for MoveOnly analyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#585](https://github.com/sator-imaging/MeticulousAnalyzer/pull/585)
* Add tests for using var and await using var local declarations in MidFlowBranch analyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#606](https://github.com/sator-imaging/MeticulousAnalyzer/pull/606)
* Update SMA0004 and SMA8001 diagnostic messages by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#608](https://github.com/sator-imaging/MeticulousAnalyzer/pull/608)
* Add format arguments to LocalizableResourceString for diagnostic descriptor descriptions by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#610](https://github.com/sator-imaging/MeticulousAnalyzer/pull/610)
* Refactor string resources to remove _Description and __MD_DESC__ by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#619](https://github.com/sator-imaging/MeticulousAnalyzer/pull/619)
* Add performance idiom to AGENTS.md by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#621](https://github.com/sator-imaging/MeticulousAnalyzer/pull/621)
* Refactor MidFlowBranchAnalyzer to use IsInLoop helper method by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#624](https://github.com/sator-imaging/MeticulousAnalyzer/pull/624)
* Refactor while loops to do-while loops when condition met at start by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#630](https://github.com/sator-imaging/MeticulousAnalyzer/pull/630)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.1.0...v5.2.0


## [5.2.0-rc.15](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.2.0-rc.15) (2026-09-06)

### 🚀 Features
* Update `SMA8032` non-local exit exemption for loop-terminal `return`s / `throw`s by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#626](https://github.com/sator-imaging/MeticulousAnalyzer/pull/626)
### ✨ Bug Fixes
* Fix diagnostic report failures due to null location checks by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#623](https://github.com/sator-imaging/MeticulousAnalyzer/pull/623)
### 📖 Documentation
* docs: Reflect changes to MidFlowBranch analyzer in README files by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#622](https://github.com/sator-imaging/MeticulousAnalyzer/pull/622)
### 📚 Other Changes
* Add performance idiom to AGENTS.md by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#621](https://github.com/sator-imaging/MeticulousAnalyzer/pull/621)
* Refactor MidFlowBranchAnalyzer to use IsInLoop helper method by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#624](https://github.com/sator-imaging/MeticulousAnalyzer/pull/624)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.2.0-rc.14...v5.2.0-rc.15


## [5.2.0-rc.14](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.2.0-rc.14) (2026-09-06)

### 🚀 Features
* Add `SMA8032` warning diagnostic for return in loops by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#615](https://github.com/sator-imaging/MeticulousAnalyzer/pull/615)
* Exempt last if statement at method or loop root level from completeness check (`MidFlowBranchAnalyzer`) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#618](https://github.com/sator-imaging/MeticulousAnalyzer/pull/618)
### ✨ Bug Fixes
* fix(analyzer): report `SMA7010` / `SMA7011` location on var or type syntax by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#616](https://github.com/sator-imaging/MeticulousAnalyzer/pull/616)
### 📖 Documentation
* Merge tuple declarations into local variable declarations in READMEs by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#614](https://github.com/sator-imaging/MeticulousAnalyzer/pull/614)
* docs: chore by [@sator-imaging](https://github.com/sator-imaging) in [#617](https://github.com/sator-imaging/MeticulousAnalyzer/pull/617)
### 📚 Other Changes
* Refactor string resources to remove _Description and __MD_DESC__ by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#619](https://github.com/sator-imaging/MeticulousAnalyzer/pull/619)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.2.0-rc.13...v5.2.0-rc.14


## [5.2.0-rc.13](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.2.0-rc.13) (2026-09-05)

### ✨ Bug Fixes
* Support file-scoped namespaces in FlakyInitializationAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#611](https://github.com/sator-imaging/MeticulousAnalyzer/pull/611)
### 📚 Other Changes
* Add format arguments to LocalizableResourceString for diagnostic descriptor descriptions by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#610](https://github.com/sator-imaging/MeticulousAnalyzer/pull/610)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.2.0-rc.12...v5.2.0-rc.13


## [5.2.0-rc.12](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.2.0-rc.12) (2026-09-05)

### 📖 Documentation
* docs: update MidFlowBranch documentation in READMEs (en/ja/zh) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#605](https://github.com/sator-imaging/MeticulousAnalyzer/pull/605)
* docs: update for AI agents by [@sator-imaging](https://github.com/sator-imaging) in [#607](https://github.com/sator-imaging/MeticulousAnalyzer/pull/607)
### 📚 Other Changes
* Add tests for using var and await using var local declarations in MidFlowBranch analyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#606](https://github.com/sator-imaging/MeticulousAnalyzer/pull/606)
* Update SMA0004 and SMA8001 diagnostic messages by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#608](https://github.com/sator-imaging/MeticulousAnalyzer/pull/608)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.2.0-rc.11...v5.2.0-rc.12


## [5.2.0-rc.11](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.2.0-rc.11) (2026-09-04)

### ✨ Bug Fixes
* Remove redundant HasEarlyExitMarker check in `MidFlowBranchAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#602](https://github.com/sator-imaging/MeticulousAnalyzer/pull/602)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.2.0-rc.10...v5.2.0-rc.11


## [5.2.0-rc.10](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.2.0-rc.10) (2026-09-04)

### 🚀 Features
* feat: Allow up to 1 method call on early exit in `SMA8031` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#598](https://github.com/sator-imaging/MeticulousAnalyzer/pull/598)
* Update `MidFlowBranch` analyzer implementation and docs by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#599](https://github.com/sator-imaging/MeticulousAnalyzer/pull/599)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.2.0-rc.9...v5.2.0-rc.10


## [5.2.0-rc.9](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.2.0-rc.9) (2026-09-03)

### ✨ Bug Fixes
* Update MidFlowBranchAnalyzer to mark main flow when if statement has else clause by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#594](https://github.com/sator-imaging/MeticulousAnalyzer/pull/594)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.2.0-rc.8...v5.2.0-rc.9


## [5.2.0-rc.8](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.2.0-rc.8) (2026-09-03)

### 🚀 Features
* Add exemption member names from Interlocked by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#586](https://github.com/sator-imaging/MeticulousAnalyzer/pull/586)
* Add `SMA8031`: State Change in Early Return by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#584](https://github.com/sator-imaging/MeticulousAnalyzer/pull/584)
* Exempt repeated local declaration before first if statement by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#588](https://github.com/sator-imaging/MeticulousAnalyzer/pull/588)
* Add suppression comment support to MidFlowBranch analyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#589](https://github.com/sator-imaging/MeticulousAnalyzer/pull/589)
### 📚 Other Changes
* test: increase coverage for OmittableArgumentAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#579](https://github.com/sator-imaging/MeticulousAnalyzer/pull/579)
* Centralize unwrapping operations and syntax in Core.cs by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#575](https://github.com/sator-imaging/MeticulousAnalyzer/pull/575)
* Add unit tests for incomplete if statements in MidFlowBranch analyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#583](https://github.com/sator-imaging/MeticulousAnalyzer/pull/583)
* Add record struct test for MoveOnly analyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#585](https://github.com/sator-imaging/MeticulousAnalyzer/pull/585)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.2.0-rc.7...v5.2.0-rc.8


## [5.2.0-rc.7](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.2.0-rc.7) (2026-09-01)

### 🚀 Features
* Exempt Add, Remove, and Search member names in LiteralBranchAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#578](https://github.com/sator-imaging/MeticulousAnalyzer/pull/578)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.2.0-rc.6...v5.2.0-rc.7


## [5.2.0-rc.6](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.2.0-rc.6) (2026-09-01)

### ✨ Bug Fixes
* fix: `SMA8030` false positive for break/continue in nested loops by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#576](https://github.com/sator-imaging/MeticulousAnalyzer/pull/576)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.2.0-rc.5...v5.2.0-rc.6


## [5.2.0-rc.5](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.2.0-rc.5) (2026-09-01)

### 🚀 Features
* Update `MidFlowBranch` analyzer main flow detection logic by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#559](https://github.com/sator-imaging/MeticulousAnalyzer/pull/559)
* feat: Add `SMA8004` System namespace and CancellationToken exemption by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#560](https://github.com/sator-imaging/MeticulousAnalyzer/pull/560)
* Exempt 0 pattern match comparisons for Length/Count/IndexOf (SMA8021) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#561](https://github.com/sator-imaging/MeticulousAnalyzer/pull/561)
* Add break and goto support to MidFlowBranchAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#567](https://github.com/sator-imaging/MeticulousAnalyzer/pull/567)
### 📖 Documentation
* Update MoveOnly string resources and RULES.md by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#562](https://github.com/sator-imaging/MeticulousAnalyzer/pull/562)
### 📚 Other Changes
* Add tests for generic parameters with in/ref modifiers in `MoveOnlyAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#564](https://github.com/sator-imaging/MeticulousAnalyzer/pull/564)
* Add unit tests for MidFlowBranchAnalyzer (SMA8030) exit variants by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#565](https://github.com/sator-imaging/MeticulousAnalyzer/pull/565)
* Add MoveOnly analyzer tests and update README docs by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#563](https://github.com/sator-imaging/MeticulousAnalyzer/pull/563)
* Centralize detection logic of Task-like type symbol in Core.cs by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#566](https://github.com/sator-imaging/MeticulousAnalyzer/pull/566)
* Add compliant unit tests for MidFlowBranchAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#568](https://github.com/sator-imaging/MeticulousAnalyzer/pull/568)
* Add unit tests for property subpatterns and yield break by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#572](https://github.com/sator-imaging/MeticulousAnalyzer/pull/572)
* Centralize unwrapping conversionOperation by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#571](https://github.com/sator-imaging/MeticulousAnalyzer/pull/571)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.2.0-rc.4...v5.2.0-rc.5


## [5.2.0-rc.4](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.2.0-rc.4) (2026-08-30)

### 🚀 Features
* Exempt `0` comparisons in loop conditions in `LiteralBranchAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#546](https://github.com/sator-imaging/MeticulousAnalyzer/pull/546)
* Add `SMA0095` diagnostic to disallow MoveOnly struct lambda captures by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#549](https://github.com/sator-imaging/MeticulousAnalyzer/pull/549)
* Exempt `0` for member access containing `*Count*`, `*Length*`, or `*IndexOf*` in `LiteralBranchAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#547](https://github.com/sator-imaging/MeticulousAnalyzer/pull/547)
* Add support for `NoCopy` attribute in `MoveOnlyAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#550](https://github.com/sator-imaging/MeticulousAnalyzer/pull/550)
* Add `SMA8004` analyzer for omittable arguments by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#553](https://github.com/sator-imaging/MeticulousAnalyzer/pull/553)
* Restrict MoveOnly out parameter declarations and value returns by [@sator-imaging](https://github.com/sator-imaging) in [#556](https://github.com/sator-imaging/MeticulousAnalyzer/pull/556)
### 📚 Other Changes
* Add tests for MoveOnlyAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#548](https://github.com/sator-imaging/MeticulousAnalyzer/pull/548)
* Add ref-returning MoveOnly struct and ref local unit tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#552](https://github.com/sator-imaging/MeticulousAnalyzer/pull/552)
* Update README documentation for Literal Branch and MoveOnly analyzers by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#554](https://github.com/sator-imaging/MeticulousAnalyzer/pull/554)
* Enforce explicit StringComparison for string containment checks by [@sator-imaging](https://github.com/sator-imaging) in [#555](https://github.com/sator-imaging/MeticulousAnalyzer/pull/555)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.2.0-rc.3...v5.2.0-rc.4


## [5.2.0-rc.3](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.2.0-rc.3) (2026-08-28)

### 🚀 Features
* Implement `MoveOnly` struct analyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#529](https://github.com/sator-imaging/MeticulousAnalyzer/pull/529)
* Add `SMA0094` diagnostic to prevent casting MoveOnly types without `Move()` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#541](https://github.com/sator-imaging/MeticulousAnalyzer/pull/541)
### 📚 Other Changes
* Add MoveOnlyStructAnalyzer unit tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#539](https://github.com/sator-imaging/MeticulousAnalyzer/pull/539)
* Add MoveOnlyAnalyzer test for public Move() method by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#540](https://github.com/sator-imaging/MeticulousAnalyzer/pull/540)
* Update diagnostic categories to Core.CategoryPrefix + nameof(analyzerClassName) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#542](https://github.com/sator-imaging/MeticulousAnalyzer/pull/542)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.2.0-rc.2...v5.2.0-rc.3


## [5.2.0-rc.2](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.2.0-rc.2) (2026-08-28)

### 🚀 Features
* Add support for continue statements to `MidFlowBranchAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#534](https://github.com/sator-imaging/MeticulousAnalyzer/pull/534)
### 📚 Other Changes
* Add unit tests for MidFlowBranchAnalyzer (SMA8030) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#536](https://github.com/sator-imaging/MeticulousAnalyzer/pull/536)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.2.0-rc.1...v5.2.0-rc.2


## [5.2.0-rc.1](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.2.0-rc.1) (2026-08-28)

### 🚀 Features
* Add `SMA8030` MidFlowReturnAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#530](https://github.com/sator-imaging/MeticulousAnalyzer/pull/530)
### 📚 Other Changes
* refactor: rename to MidFlowBranchAnalyzer by [@sator-imaging](https://github.com/sator-imaging) in [#531](https://github.com/sator-imaging/MeticulousAnalyzer/pull/531)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.1.0...v5.2.0-rc.1


## [5.1.0](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.1.0) (2026-08-25)

### 📣 Breaking Changes ⚠
* Change `SMA7030` (AnonymousObjectCreationAnalyzer) to `SMA7040` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#485](https://github.com/sator-imaging/MeticulousAnalyzer/pull/485)
### 🚀 Features
* feat: Implement `SMA7020` analyzer for `AggressiveInlining` of public members by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#473](https://github.com/sator-imaging/MeticulousAnalyzer/pull/473)
* Implement `AnonymousObjectCreationAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#482](https://github.com/sator-imaging/MeticulousAnalyzer/pull/482)
* Add `ParamsArgumentAnalyzer` (SMA7030) and Code Fix Provider by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#480](https://github.com/sator-imaging/MeticulousAnalyzer/pull/480)
* implement `SMA8020` and `SMA8021` literal branch analyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#474](https://github.com/sator-imaging/MeticulousAnalyzer/pull/474)
* perf: Refactor `FlakyInitializationAnalyzer`: cross-file caching and initializer collection by [@sator-imaging](https://github.com/sator-imaging) in [#493](https://github.com/sator-imaging/MeticulousAnalyzer/pull/493)
* Update `LiteralBranchAnalyzer` to support `char` literals in pattern expressions by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#497](https://github.com/sator-imaging/MeticulousAnalyzer/pull/497)
* Consider containing type visibility in `MethodImplAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#503](https://github.com/sator-imaging/MeticulousAnalyzer/pull/503)
* Add suppression comment support for `LiteralBranchAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#514](https://github.com/sator-imaging/MeticulousAnalyzer/pull/514)
* Distinguish `string` and `char` literal branch diagnostics (`SMA8022` / `SMA8023`) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#518](https://github.com/sator-imaging/MeticulousAnalyzer/pull/518)
* Require `/* Why: ` prefix for `LiteralBranchAnalyzer` suppression comment by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#521](https://github.com/sator-imaging/MeticulousAnalyzer/pull/521)
### 📖 Documentation
* docs: update Disposable Analysis description in README by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#506](https://github.com/sator-imaging/MeticulousAnalyzer/pull/506)
* Update DocsGen and populate `__MD_DESC__` section descriptions by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#507](https://github.com/sator-imaging/MeticulousAnalyzer/pull/507)
### 📚 Other Changes
* Add test for disposableAnalyzer compliant await task as argument by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#471](https://github.com/sator-imaging/MeticulousAnalyzer/pull/471)
* Add missing SMA8011 resource properties to ResourceStringTest by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#475](https://github.com/sator-imaging/MeticulousAnalyzer/pull/475)
* Increase BurstLinq Test Coverage by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#478](https://github.com/sator-imaging/MeticulousAnalyzer/pull/478)
* Increase Analyzer Line and Branch Coverage by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#479](https://github.com/sator-imaging/MeticulousAnalyzer/pull/479)
* test: Refactor inline expected diagnostics to local variables by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#481](https://github.com/sator-imaging/MeticulousAnalyzer/pull/481)
* Eliminate Linq from ParamsArgumentAnalyzer.cs by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#488](https://github.com/sator-imaging/MeticulousAnalyzer/pull/488)
* refactor: prefer base syntax type by [@sator-imaging](https://github.com/sator-imaging) in [#494](https://github.com/sator-imaging/MeticulousAnalyzer/pull/494)
* chore: remove unnecessary attributes by [@sator-imaging](https://github.com/sator-imaging) in [#500](https://github.com/sator-imaging/MeticulousAnalyzer/pull/500)
* Add LiteralBranchAnalyzer tests for statement and ternary condition by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#515](https://github.com/sator-imaging/MeticulousAnalyzer/pull/515)
* Add LiteralBranchAnalyzer pattern match tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#513](https://github.com/sator-imaging/MeticulousAnalyzer/pull/513)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.0.0...v5.1.0


## [5.1.0-rc.13](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.1.0-rc.13) (2026-08-24)

### 🚀 Features
* Require `/* Why: ` prefix for `LiteralBranchAnalyzer` suppression comment by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#521](https://github.com/sator-imaging/MeticulousAnalyzer/pull/521)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.1.0-rc.12...v5.1.0-rc.13


## [5.1.0-rc.12](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.1.0-rc.12) (2026-08-24)

### 🚀 Features
* Distinguish string and char literal branch diagnostics (SMA8022 / SMA8023) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#518](https://github.com/sator-imaging/MeticulousAnalyzer/pull/518)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.1.0-rc.11...v5.1.0-rc.12


## [5.1.0-rc.11](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.1.0-rc.11) (2026-08-24)

### 🚀 Features
* Add suppression comment support for LiteralBranchAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#514](https://github.com/sator-imaging/MeticulousAnalyzer/pull/514)
### 📚 Other Changes
* Add LiteralBranchAnalyzer tests for statement and ternary condition by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#515](https://github.com/sator-imaging/MeticulousAnalyzer/pull/515)
* Add LiteralBranchAnalyzer pattern match tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#513](https://github.com/sator-imaging/MeticulousAnalyzer/pull/513)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.1.0-rc.10...v5.1.0-rc.11


## [5.1.0-rc.10](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.1.0-rc.10) (2026-08-21)

### 📖 Documentation
* docs: update Disposable Analysis description in README by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#506](https://github.com/sator-imaging/MeticulousAnalyzer/pull/506)
### 📚 Other Changes
* Update DocsGen and populate __MD_DESC__ section descriptions by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#507](https://github.com/sator-imaging/MeticulousAnalyzer/pull/507)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.1.0-rc.9...v5.1.0-rc.10


## [5.1.0-rc.9](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.1.0-rc.9) (2026-08-20)

### 🚀 Features
* Consider containing type visibility in `MethodImplAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#503](https://github.com/sator-imaging/MeticulousAnalyzer/pull/503)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.1.0-rc.8...v5.1.0-rc.9


## [5.1.0-rc.8](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.1.0-rc.8) (2026-08-20)

### 📚 Other Changes
* chore: remove unnecessary attributes by [@sator-imaging](https://github.com/sator-imaging) in [#500](https://github.com/sator-imaging/MeticulousAnalyzer/pull/500)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.1.0-rc.7...v5.1.0-rc.8


## [5.1.0-rc.7](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.1.0-rc.7) (2026-08-20)

### 🚀 Features
* Update LiteralBranchAnalyzer to support char literals in pattern expressions by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#497](https://github.com/sator-imaging/MeticulousAnalyzer/pull/497)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.1.0-rc.6...v5.1.0-rc.7


## [5.1.0-rc.6](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.1.0-rc.6) (2026-08-13)

### 🚀 Features
* Refactor FlakyInitializationAnalyzer: cross-file caching and initializer collection by [@sator-imaging](https://github.com/sator-imaging) in [#493](https://github.com/sator-imaging/MeticulousAnalyzer/pull/493)
### 📚 Other Changes
* refactor: prefer base syntax type by [@sator-imaging](https://github.com/sator-imaging) in [#494](https://github.com/sator-imaging/MeticulousAnalyzer/pull/494)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.1.0-rc.5...v5.1.0-rc.6


## [5.1.0-rc.5](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.1.0-rc.5) (2026-08-13)

### 🚀 Features
* implement `SMA8020` and `SMA8021` literal branch analyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#474](https://github.com/sator-imaging/MeticulousAnalyzer/pull/474)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.1.0-rc.4...v5.1.0-rc.5


## [5.1.0-rc.4](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.1.0-rc.4) (2026-08-12)

### 🚀 Features
* Add ParamsArgumentAnalyzer (SMA7030) and Code Fix Provider by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#480](https://github.com/sator-imaging/MeticulousAnalyzer/pull/480)
### 📚 Other Changes
* Eliminate Linq from ParamsArgumentAnalyzer.cs by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#488](https://github.com/sator-imaging/MeticulousAnalyzer/pull/488)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.1.0-rc.3...v5.1.0-rc.4


## [5.1.0-rc.3](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.1.0-rc.3) (2026-08-07)

### 📣 Breaking Changes ⚠
* Change `SMA7030` to `SMA7040` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#485](https://github.com/sator-imaging/MeticulousAnalyzer/pull/485)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.1.0-rc.2...v5.1.0-rc.3


## [5.1.0-rc.2](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.1.0-rc.2) (2026-08-07)

### 🚀 Features
* Implement `SMA7030` AnonymousObjectCreationAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#482](https://github.com/sator-imaging/MeticulousAnalyzer/pull/482)
### 📚 Other Changes
* Increase BurstLinq Test Coverage by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#478](https://github.com/sator-imaging/MeticulousAnalyzer/pull/478)
* Increase Analyzer Line and Branch Coverage by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#479](https://github.com/sator-imaging/MeticulousAnalyzer/pull/479)
* test: Refactor inline expected diagnostics to local variables by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#481](https://github.com/sator-imaging/MeticulousAnalyzer/pull/481)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.1.0-rc.1...v5.1.0-rc.2


## [5.1.0-rc.1](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.1.0-rc.1) (2026-07-30)

### 🚀 Features
* feat: Implement `SMA7020` analyzer for AggressiveInlining of public members by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#473](https://github.com/sator-imaging/MeticulousAnalyzer/pull/473)
### 📚 Other Changes
* Add test for disposableAnalyzer compliant await task as argument by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#471](https://github.com/sator-imaging/MeticulousAnalyzer/pull/471)
* Add missing SMA8011 resource properties to ResourceStringTest by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#475](https://github.com/sator-imaging/MeticulousAnalyzer/pull/475)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.0.0...v5.1.0-rc.1


## [5.0.0](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.0.0) (2026-07-20)

### 📣 Breaking Changes ⚠
* Drop special handling for HasFlag in EnumAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#183](https://github.com/sator-imaging/MeticulousAnalyzer/pull/183)
* feat!: drop `.vsix` support by [@sator-imaging](https://github.com/sator-imaging) in [#271](https://github.com/sator-imaging/MeticulousAnalyzer/pull/271)
* feat!: AI created icon is refined by AI by [@sator-imaging](https://github.com/sator-imaging) in [#302](https://github.com/sator-imaging/MeticulousAnalyzer/pull/302)
* feat: remove VisualBasic things by [@sator-imaging](https://github.com/sator-imaging) in [#311](https://github.com/sator-imaging/MeticulousAnalyzer/pull/311)
* Configuration update: use enable/disable for boolean settings by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#410](https://github.com/sator-imaging/MeticulousAnalyzer/pull/410)
* Update `ExplicitNumberDeclarationAnalyzer` to report diagnostics on `var` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#460](https://github.com/sator-imaging/MeticulousAnalyzer/pull/460)
* StaticMemberAnalyzer (SMA) is now `SatorImaging.MeticulousAnalyzer` (SMA) by [@sator-imaging](https://github.com/sator-imaging) in [#466](https://github.com/sator-imaging/MeticulousAnalyzer/pull/466)
### 🚀 Features
* Update Argument Analyzer for string/char and constructors by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#187](https://github.com/sator-imaging/MeticulousAnalyzer/pull/187)
* Add task local variable tracking feature by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#190](https://github.com/sator-imaging/MeticulousAnalyzer/pull/190)
* perf & refactor by [@sator-imaging](https://github.com/sator-imaging) in [#210](https://github.com/sator-imaging/MeticulousAnalyzer/pull/210)
* Add ExplicitNumberDeclarationAnalyzer (SMA8001) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#208](https://github.com/sator-imaging/MeticulousAnalyzer/pull/208)
* Add ternary expression support to DisposableAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#214](https://github.com/sator-imaging/MeticulousAnalyzer/pull/214)
* Implicit boxing suppression and README updates by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#216](https://github.com/sator-imaging/MeticulousAnalyzer/pull/216)
* Add explicit number analyzer tests for members and method returns by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#217](https://github.com/sator-imaging/MeticulousAnalyzer/pull/217)
* Add Null Suppression analyzer and code fix (SMA8002) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#212](https://github.com/sator-imaging/MeticulousAnalyzer/pull/212)
* Update ArgumentAnalyzer: Boolean parameter exemption for 'true'/'false' methods by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#225](https://github.com/sator-imaging/MeticulousAnalyzer/pull/225)
* feat(disposable): massive refactor by [@sator-imaging](https://github.com/sator-imaging) in [#248](https://github.com/sator-imaging/MeticulousAnalyzer/pull/248)
* feat: coding assistance diagnostics by [@sator-imaging](https://github.com/sator-imaging) in [#262](https://github.com/sator-imaging/MeticulousAnalyzer/pull/262)
* feat: Allow Math and Mathf in SMA8000 analysis by [@sator-imaging](https://github.com/sator-imaging) in [#267](https://github.com/sator-imaging/MeticulousAnalyzer/pull/267)
* Expand LambdaAnalyzer delegate support and add async tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#265](https://github.com/sator-imaging/MeticulousAnalyzer/pull/265)
* feat: relax SMA8000 by [@sator-imaging](https://github.com/sator-imaging) in [#310](https://github.com/sator-imaging/MeticulousAnalyzer/pull/310)
* perf: linq by [@sator-imaging](https://github.com/sator-imaging) in [#338](https://github.com/sator-imaging/MeticulousAnalyzer/pull/338)
* perf: add benchmark for Linq_Where.ToImmutableArray by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#339](https://github.com/sator-imaging/MeticulousAnalyzer/pull/339)
* Add cross-file static initialization tests by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#337](https://github.com/sator-imaging/MeticulousAnalyzer/pull/337)
* feat: add params support to named argument analysis and codefix by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#345](https://github.com/sator-imaging/MeticulousAnalyzer/pull/345)
* feat: add ToDiagnosticMessageName helper for generic type display by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#350](https://github.com/sator-imaging/MeticulousAnalyzer/pull/350)
* feat: Add SMA7010/SMA7011 System.Reflection usage analyzers by [@sator-ai-dev](https://github.com/sator-ai-dev) in [#374](https://github.com/sator-imaging/MeticulousAnalyzer/pull/374)
* feat: Update ExplicitNumberDeclarationAnalyzer to handle out var and foreach by [@sator-imaging](https://github.com/sator-imaging) in [#391](https://github.com/sator-imaging/MeticulousAnalyzer/pull/391)
* feat: Add SMA0080: internal cross-namespace access analyzer by [@sator-ai-dev](https://github.com/sator-ai-dev) in [#367](https://github.com/sator-imaging/MeticulousAnalyzer/pull/367)
* feat: add `object` as an omittable first argument type by [@sator-imaging](https://github.com/sator-imaging) in [#408](https://github.com/sator-imaging/MeticulousAnalyzer/pull/408)
* Exempt single-argument System namespace methods from SMA8000 by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#412](https://github.com/sator-imaging/MeticulousAnalyzer/pull/412)
* Allow internal access for Core namespaces by [@sator-imaging](https://github.com/sator-imaging) in [#409](https://github.com/sator-imaging/MeticulousAnalyzer/pull/409)
* BurstLinq Performance Optimizations and Concrete Overloads by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#401](https://github.com/sator-imaging/MeticulousAnalyzer/pull/401)
* perf: remove unnecessary check by [@sator-imaging](https://github.com/sator-imaging) in [#431](https://github.com/sator-imaging/MeticulousAnalyzer/pull/431)
* Exempt generated code from internal namespace access analyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#428](https://github.com/sator-imaging/MeticulousAnalyzer/pull/428)
* Add new `catch` analyzer (SMA8010) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#420](https://github.com/sator-imaging/MeticulousAnalyzer/pull/420)
* Implement `SMA8011`: Catch-All Block Without Throw Analyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#449](https://github.com/sator-imaging/MeticulousAnalyzer/pull/449)
* Add new debug assertion analyzer `SMA8003` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#448](https://github.com/sator-imaging/MeticulousAnalyzer/pull/448)
* Update `DebugAssertAnalyzer` to check for method names starting with `Assert` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#456](https://github.com/sator-imaging/MeticulousAnalyzer/pull/456)
### ✨ Bug Fixes
* fix: more accurate argument detection by [@sator-imaging](https://github.com/sator-imaging) in [#198](https://github.com/sator-imaging/MeticulousAnalyzer/pull/198)
* fix and refactor by [@sator-imaging](https://github.com/sator-imaging) in [#199](https://github.com/sator-imaging/MeticulousAnalyzer/pull/199)
* Fix Enum analyzer null-conditional access support by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#195](https://github.com/sator-imaging/MeticulousAnalyzer/pull/195)
* fix: broken codefixes by recalculating nodes from diagnostics in Fix All scenarios by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#228](https://github.com/sator-imaging/MeticulousAnalyzer/pull/228)
* Fix "Fix All" support in NamedArgumentCodeFixProvider (SMA8000) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#229](https://github.com/sator-imaging/MeticulousAnalyzer/pull/229)
* fix: CLI 'Fix All' functionality by aligning equivalenceKey with title by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#233](https://github.com/sator-imaging/MeticulousAnalyzer/pull/233)
* fix: disposable analyzer misdetection by [@sator-imaging](https://github.com/sator-imaging) in [#237](https://github.com/sator-imaging/MeticulousAnalyzer/pull/237)
* Fix: Task discard is not recognized by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#239](https://github.com/sator-imaging/MeticulousAnalyzer/pull/239)
* Fix keyword handling and trivia preservation in LambdaStaticCodeFixProvider by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#264](https://github.com/sator-imaging/MeticulousAnalyzer/pull/264)
* fix: suppression comment for untracked cast by [@sator-imaging](https://github.com/sator-imaging) in [#301](https://github.com/sator-imaging/MeticulousAnalyzer/pull/301)
* fix: lol by [@sator-imaging](https://github.com/sator-imaging) in [#309](https://github.com/sator-imaging/MeticulousAnalyzer/pull/309)
* fix(codefix): preserve separator trivia in EnumObfuscationCodeFixProvider by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#347](https://github.com/sator-imaging/MeticulousAnalyzer/pull/347)
* fix: add SMA0032 suppress info and clean up Description strings by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#351](https://github.com/sator-imaging/MeticulousAnalyzer/pull/351)
* Allow `yield return` in DisposableAnalyzer (SMA0040) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#405](https://github.com/sator-imaging/MeticulousAnalyzer/pull/405)
* fix: internal namespace analyzer `nameof` member reference fix by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#407](https://github.com/sator-imaging/MeticulousAnalyzer/pull/407)
* Fix SMA0040 false positive with null-coalescing operator by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#404](https://github.com/sator-imaging/MeticulousAnalyzer/pull/404)
* Fix infinite loop in InternalNamespaceAccessAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#423](https://github.com/sator-imaging/MeticulousAnalyzer/pull/423)
* Support `await` operations in `DisposableAnalyzer` by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#457](https://github.com/sator-imaging/MeticulousAnalyzer/pull/457)
### 📖 Documentation
* Add helper diagnostic message to rule SMA8000 by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#189](https://github.com/sator-imaging/MeticulousAnalyzer/pull/189)
* Reflect ArgumentAnalyzer updates in READMEs by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#194](https://github.com/sator-imaging/MeticulousAnalyzer/pull/194)
* Update Argument Analyzer documentation in READMEs by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#203](https://github.com/sator-imaging/MeticulousAnalyzer/pull/203)
* Update READMEs for test framework exemption clarification by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#227](https://github.com/sator-imaging/MeticulousAnalyzer/pull/227)
* Update SMA8002 TIP block and resx strings by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#243](https://github.com/sator-imaging/MeticulousAnalyzer/pull/243)
* docs: add test conventions README by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#340](https://github.com/sator-imaging/MeticulousAnalyzer/pull/340)
* docs: update FixAllTest conventions in test/README.md by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#346](https://github.com/sator-imaging/MeticulousAnalyzer/pull/346)
* Update diagnostic messages: tone, suppression help, cleanup by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#349](https://github.com/sator-imaging/MeticulousAnalyzer/pull/349)
* docs: simplify by [@sator-imaging](https://github.com/sator-imaging) in [#363](https://github.com/sator-imaging/MeticulousAnalyzer/pull/363)
* Update README table of contents by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#365](https://github.com/sator-imaging/MeticulousAnalyzer/pull/365)
* docs: Update TOC label for RULES.md in README files by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#368](https://github.com/sator-imaging/MeticulousAnalyzer/pull/368)
* Update README toc items by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#369](https://github.com/sator-imaging/MeticulousAnalyzer/pull/369)
* docs: reorganize by [@sator-imaging](https://github.com/sator-imaging) in [#440](https://github.com/sator-imaging/MeticulousAnalyzer/pull/440)
* docs: document CatchAnalyzer in Analysis for Code Review (EN/JA/ZH) by [@sator-imaging](https://github.com/sator-imaging) in [#442](https://github.com/sator-imaging/MeticulousAnalyzer/pull/442)
* Update CatchAnalyzer documentation for catch-all restrictions by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#452](https://github.com/sator-imaging/MeticulousAnalyzer/pull/452)
* docs: styling by [@sator-imaging](https://github.com/sator-imaging) in [#461](https://github.com/sator-imaging/MeticulousAnalyzer/pull/461)
* Add enum.HasFlag workaround documentation to READMEs by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#464](https://github.com/sator-imaging/MeticulousAnalyzer/pull/464)
### 📚 Other Changes
* Update SMA0043 reporting to include both type and members by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#184](https://github.com/sator-imaging/MeticulousAnalyzer/pull/184)
* Don't report SMA0043 on type identifier by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#188](https://github.com/sator-imaging/MeticulousAnalyzer/pull/188)
* Refactor ArgumentAnalyzer to merge SyntaxNode and Operation analysis logic by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#191](https://github.com/sator-imaging/MeticulousAnalyzer/pull/191)
* Work/update argument analyzer tests by [@sator-imaging](https://github.com/sator-imaging) in [#193](https://github.com/sator-imaging/MeticulousAnalyzer/pull/193)
* Work/update argument analyzer boolean expression by [@sator-imaging](https://github.com/sator-imaging) in [#202](https://github.com/sator-imaging/MeticulousAnalyzer/pull/202)
* Add implicit conversion tests to ArgumentAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#205](https://github.com/sator-imaging/MeticulousAnalyzer/pull/205)
* Update terminology to "Async context analysis" by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#204](https://github.com/sator-imaging/MeticulousAnalyzer/pull/204)
* Centralize suppression comment handling by [@sator-imaging](https://github.com/sator-imaging) in [#209](https://github.com/sator-imaging/MeticulousAnalyzer/pull/209)
* Add unit tests for builtin primitives and disposable field suppression by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#211](https://github.com/sator-imaging/MeticulousAnalyzer/pull/211)
* optimize by [@sator-imaging](https://github.com/sator-imaging) in [#218](https://github.com/sator-imaging/MeticulousAnalyzer/pull/218)
* optimize phase 1 by [@sator-imaging](https://github.com/sator-imaging) in [#222](https://github.com/sator-imaging/MeticulousAnalyzer/pull/222)
* simplify by [@sator-imaging](https://github.com/sator-imaging) in [#226](https://github.com/sator-imaging/MeticulousAnalyzer/pull/226)
* Optimize codefix providers and remove redundant checks by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#234](https://github.com/sator-imaging/MeticulousAnalyzer/pull/234)
* style by [@sator-imaging](https://github.com/sator-imaging) in [#240](https://github.com/sator-imaging/MeticulousAnalyzer/pull/240)
* Update Null suppression diagnostic message and documentation by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#241](https://github.com/sator-imaging/MeticulousAnalyzer/pull/241)
* Update EnumAnalyzer and comment suppression logic by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#242](https://github.com/sator-imaging/MeticulousAnalyzer/pull/242)
* refactor: DocsGen by [@sator-imaging](https://github.com/sator-imaging) in [#249](https://github.com/sator-imaging/MeticulousAnalyzer/pull/249)
* refactor: AnalyzerDebug by [@sator-imaging](https://github.com/sator-imaging) in [#250](https://github.com/sator-imaging/MeticulousAnalyzer/pull/250)
* Add Fix All emulation tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#256](https://github.com/sator-imaging/MeticulousAnalyzer/pull/256)
* Add DisposableAnalyzer foreach tests and fix enumerator false positives by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#258](https://github.com/sator-imaging/MeticulousAnalyzer/pull/258)
* test: fix xplat problem by [@sator-imaging](https://github.com/sator-imaging) in [#268](https://github.com/sator-imaging/MeticulousAnalyzer/pull/268)
* Update FixAll tests with leading and trailing trivia by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#270](https://github.com/sator-imaging/MeticulousAnalyzer/pull/270)
* Add FixAllTest for LambdaAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#269](https://github.com/sator-imaging/MeticulousAnalyzer/pull/269)
* Rename test methods to follow standard pattern by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#273](https://github.com/sator-imaging/MeticulousAnalyzer/pull/273)
* chore: remove AssemblyInfo.cs by [@sator-imaging](https://github.com/sator-imaging) in [#278](https://github.com/sator-imaging/MeticulousAnalyzer/pull/278)
* Update README Table of Contents to align with implementation by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#277](https://github.com/sator-imaging/MeticulousAnalyzer/pull/277)
* refactor: massive csproj update by [@sator-imaging](https://github.com/sator-imaging) in [#279](https://github.com/sator-imaging/MeticulousAnalyzer/pull/279)
* Test Update Phase 1.5: Renaming and Duplicate Removal by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#275](https://github.com/sator-imaging/MeticulousAnalyzer/pull/275)
* Test Update phase 2.1: Reorganize SMA000* tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#283](https://github.com/sator-imaging/MeticulousAnalyzer/pull/283)
* Reorganize SMA001* Analyzer Tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#284](https://github.com/sator-imaging/MeticulousAnalyzer/pull/284)
* Reorganize SMA002* Enum Tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#285](https://github.com/sator-imaging/MeticulousAnalyzer/pull/285)
* Test Update Phase 2.4: Reorganize SMA003* Tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#286](https://github.com/sator-imaging/MeticulousAnalyzer/pull/286)
* Reorganize SMA004* Tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#287](https://github.com/sator-imaging/MeticulousAnalyzer/pull/287)
* Reorganize SMA005* tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#288](https://github.com/sator-imaging/MeticulousAnalyzer/pull/288)
* Test Update phase 2.7 (SMA006*) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#289](https://github.com/sator-imaging/MeticulousAnalyzer/pull/289)
* Refactor FixAllTests by [@sator-imaging](https://github.com/sator-imaging) in [#290](https://github.com/sator-imaging/MeticulousAnalyzer/pull/290)
* Reorganize SMA007* tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#292](https://github.com/sator-imaging/MeticulousAnalyzer/pull/292)
* Test Reorganization Phase 2.9 (SMA700*) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#293](https://github.com/sator-imaging/MeticulousAnalyzer/pull/293)
* Reorganize SMA800* Test Files by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#291](https://github.com/sator-imaging/MeticulousAnalyzer/pull/291)
* refactor: reorganize folders by [@sator-imaging](https://github.com/sator-imaging) in [#294](https://github.com/sator-imaging/MeticulousAnalyzer/pull/294)
* refactor: DocsGen is now file-based app by [@sator-imaging](https://github.com/sator-imaging) in [#298](https://github.com/sator-imaging/MeticulousAnalyzer/pull/298)
* Update test method naming convention by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#306](https://github.com/sator-imaging/MeticulousAnalyzer/pull/306)
* Refactor test naming convention to {RuleId}_{Name}Tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#307](https://github.com/sator-imaging/MeticulousAnalyzer/pull/307)
* Update analyzer configuration documentation in READMEs by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#308](https://github.com/sator-imaging/MeticulousAnalyzer/pull/308)
* Implement missing SMA004* tests and fix test suite structure by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#312](https://github.com/sator-imaging/MeticulousAnalyzer/pull/312)
* test: add missing enum analyzer tests (phase 3.2) by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#313](https://github.com/sator-imaging/MeticulousAnalyzer/pull/313)
* test: increase LambdaAnalyzer coverage (SMA7000/7001/7002) by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#314](https://github.com/sator-imaging/MeticulousAnalyzer/pull/314)
* test: increase TaskAnalyzer coverage (phase 2) by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#315](https://github.com/sator-imaging/MeticulousAnalyzer/pull/315)
* Test coverage phase 3: NullSuppressionAnalyzer tests by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#316](https://github.com/sator-imaging/MeticulousAnalyzer/pull/316)
* Add comprehensive BurstLinq unit tests by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#317](https://github.com/sator-imaging/MeticulousAnalyzer/pull/317)
* Align First() exceptions to ImmutableArray with DoesNotReturn throw helper by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#322](https://github.com/sator-imaging/MeticulousAnalyzer/pull/322)
* Increase branch coverage to >= 80% with 60 new tests by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#324](https://github.com/sator-imaging/MeticulousAnalyzer/pull/324)
* Targeted branch coverage tests for DisposableAnalyzer by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#326](https://github.com/sator-imaging/MeticulousAnalyzer/pull/326)
* Remove using System.Linq from source files by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#323](https://github.com/sator-imaging/MeticulousAnalyzer/pull/323)
* Rename config-related test methods to *_Config_* convention by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#327](https://github.com/sator-imaging/MeticulousAnalyzer/pull/327)
* Reorganize config tests into ConfigTest_ files by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#329](https://github.com/sator-imaging/MeticulousAnalyzer/pull/329)
* test: add ResourceTest for coverage (no reflection) by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#331](https://github.com/sator-imaging/MeticulousAnalyzer/pull/331)
* Add BurstLinq benchmark using BenchmarkDotNet by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#328](https://github.com/sator-imaging/MeticulousAnalyzer/pull/328)
* Add CoreTest.cs to increase Core.cs coverage by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#332](https://github.com/sator-imaging/MeticulousAnalyzer/pull/332)
* test: add missing EnumAnalyzer tests from debug/EnumTests.cs by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#335](https://github.com/sator-imaging/MeticulousAnalyzer/pull/335)
* Add missing DisposableAnalyzer tests from debug/DisposableTests.cs by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#336](https://github.com/sator-imaging/MeticulousAnalyzer/pull/336)
* Update BurstLinqBenchmark to multi-target net10.0 and net5.0 by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#334](https://github.com/sator-imaging/MeticulousAnalyzer/pull/334)
* BurstLinq: add ICollection<T>.Contains fast path by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#341](https://github.com/sator-imaging/MeticulousAnalyzer/pull/341)
* BurstLinq: use ICollection<T>.CopyTo in ToArray by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#343](https://github.com/sator-imaging/MeticulousAnalyzer/pull/343)
* test: add cast-and-forget tests for (new Disposable()) as object by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#344](https://github.com/sator-imaging/MeticulousAnalyzer/pull/344)
* Rename Rule_ and RuleId_ fields to reflect actual targets by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#348](https://github.com/sator-imaging/MeticulousAnalyzer/pull/348)
* Remove xml docs to avoid unnecessary diffs by [@sator-imaging](https://github.com/sator-imaging) in [#352](https://github.com/sator-imaging/MeticulousAnalyzer/pull/352)
* Use ToDiagnosticMessageName() instead of .Name in Diagnostic.Create by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#354](https://github.com/sator-imaging/MeticulousAnalyzer/pull/354)
* Add 20 tests to increase analyzer code coverage by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#355](https://github.com/sator-imaging/MeticulousAnalyzer/pull/355)
* feat: complete ToDiagnosticMessageName migration for Diagnostic.Create by [@sator-imaging](https://github.com/sator-imaging) in [#356](https://github.com/sator-imaging/MeticulousAnalyzer/pull/356)
* Include outer type in nested type diagnostic names by [@sator-ai-dev](https://github.com/sator-ai-dev) in [#360](https://github.com/sator-imaging/MeticulousAnalyzer/pull/360)
* feat: use ToDiagnosticMessageName for all remaining Diagnostic.Create symbol args by [@sator-imaging](https://github.com/sator-imaging) in [#361](https://github.com/sator-imaging/MeticulousAnalyzer/pull/361)
* mv: debug->sandbox by [@sator-imaging](https://github.com/sator-imaging) in [#371](https://github.com/sator-imaging/MeticulousAnalyzer/pull/371)
* test: ci events by [@sator-imaging](https://github.com/sator-imaging) in [#377](https://github.com/sator-imaging/MeticulousAnalyzer/pull/377)
* Replace .WithSpan with marker syntax in tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#378](https://github.com/sator-imaging/MeticulousAnalyzer/pull/378)
* Increase test coverage for Core and Resources by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#380](https://github.com/sator-imaging/MeticulousAnalyzer/pull/380)
* Refactor code structure by [@sator-imaging](https://github.com/sator-imaging) in [#384](https://github.com/sator-imaging/MeticulousAnalyzer/pull/384)
* Refactor tests to use marker syntax instead of .WithSpan() by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#397](https://github.com/sator-imaging/MeticulousAnalyzer/pull/397)
* Add duck typing tests for DisposableAnalyzer (SMA0040) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#400](https://github.com/sator-imaging/MeticulousAnalyzer/pull/400)
* Emphasize autogenerated warning in DocsGen output by [@sator-imaging](https://github.com/sator-imaging) with [@Copilot](https://github.com/Copilot) in [#411](https://github.com/sator-imaging/MeticulousAnalyzer/pull/411)
* Add DisposableAnalyzer regression coverage for constructor-based coalesce expressions by [@sator-imaging](https://github.com/sator-imaging) with [@Copilot](https://github.com/Copilot) in [#416](https://github.com/sator-imaging/MeticulousAnalyzer/pull/416)
* Update InternalNamespaceAccessAnalyzer to report on all locations by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#434](https://github.com/sator-imaging/MeticulousAnalyzer/pull/434)
* refactor: test namespaces by [@sator-imaging](https://github.com/sator-imaging) in [#436](https://github.com/sator-imaging/MeticulousAnalyzer/pull/436)
* Add missing disposable tests for object initializers and composite expressions by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#435](https://github.com/sator-imaging/MeticulousAnalyzer/pull/435)
* chore: global namespace display by [@sator-imaging](https://github.com/sator-imaging) in [#438](https://github.com/sator-imaging/MeticulousAnalyzer/pull/438)
* refactor: tests by [@sator-imaging](https://github.com/sator-imaging) in [#437](https://github.com/sator-imaging/MeticulousAnalyzer/pull/437)
* refactor: suppression comment detection by [@sator-imaging](https://github.com/sator-imaging) in [#439](https://github.com/sator-imaging/MeticulousAnalyzer/pull/439)
* refactor: visible internal checks by [@sator-imaging](https://github.com/sator-imaging) in [#445](https://github.com/sator-imaging/MeticulousAnalyzer/pull/445)
* Remove ripgrep dependency from test-coverage workflow by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#450](https://github.com/sator-imaging/MeticulousAnalyzer/pull/450)
* chore: catch analyzer by [@sator-imaging](https://github.com/sator-imaging) in [#451](https://github.com/sator-imaging/MeticulousAnalyzer/pull/451)
* test: add custom assert method by [@sator-imaging](https://github.com/sator-imaging) in [#455](https://github.com/sator-imaging/MeticulousAnalyzer/pull/455)
* ci: post coverage as PR comment by [@sator-imaging](https://github.com/sator-imaging) in [#465](https://github.com/sator-imaging/MeticulousAnalyzer/pull/465)

### 🎉 New Contributors
* [@kiro-agent](https://github.com/kiro-agent)[bot] made their first contribution in [#313](https://github.com/sator-imaging/MeticulousAnalyzer/pull/313)
* [@sator-ai-dev](https://github.com/sator-ai-dev) made their first contribution in [#360](https://github.com/sator-imaging/MeticulousAnalyzer/pull/360)
* [@sator-imaging](https://github.com/sator-imaging) with [@Copilot](https://github.com/Copilot) made their first contribution in [#411](https://github.com/sator-imaging/MeticulousAnalyzer/pull/411)

**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v4.5.1...v5.0.0


## [5.0.0-rc.14](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.0.0-rc.14) (2026-07-20)

### 📣 Breaking Changes ⚠
* feat!: StaticMemberAnalyzer (SMA) is now `SatorImaging.MeticulousAnalyzer` (SMA) by [@sator-imaging](https://github.com/sator-imaging) in [#466](https://github.com/sator-imaging/MeticulousAnalyzer/pull/466)
### 📖 Documentation
* Add enum.HasFlag workaround documentation to READMEs by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#464](https://github.com/sator-imaging/MeticulousAnalyzer/pull/464)
### 📚 Other Changes
* ci: post coverage as PR comment by [@sator-imaging](https://github.com/sator-imaging) in [#465](https://github.com/sator-imaging/MeticulousAnalyzer/pull/465)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.0.0-rc.13...v5.0.0-rc.14


## [5.0.0-rc.13](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.0.0-rc.13) (2026-07-18)

### 📣 Breaking Changes ⚠
* Update ExplicitNumberDeclarationAnalyzer to report diagnostics on 'var' by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#460](https://github.com/sator-imaging/MeticulousAnalyzer/pull/460)
### 📖 Documentation
* docs: styling by [@sator-imaging](https://github.com/sator-imaging) in [#461](https://github.com/sator-imaging/MeticulousAnalyzer/pull/461)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.0.0-rc.12...v5.0.0-rc.13


## [5.0.0-rc.12](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.0.0-rc.12) (2026-07-16)

### 🚀 Features
* Update DebugAssertAnalyzer to check for method names starting with Assert by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#456](https://github.com/sator-imaging/MeticulousAnalyzer/pull/456)
### ✨ Bug Fixes
* Support await operations in DisposableAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#457](https://github.com/sator-imaging/MeticulousAnalyzer/pull/457)
### 📚 Other Changes
* test: add custom assert method by [@sator-imaging](https://github.com/sator-imaging) in [#455](https://github.com/sator-imaging/MeticulousAnalyzer/pull/455)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.0.0-rc.11...v5.0.0-rc.12


## [5.0.0-rc.11](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.0.0-rc.11) (2026-07-15)

### 🚀 Features
* Add new debug assertion analyzer SMA8003 by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#448](https://github.com/sator-imaging/MeticulousAnalyzer/pull/448)
### 📚 Other Changes
* Remove ripgrep dependency from test-coverage workflow by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#450](https://github.com/sator-imaging/MeticulousAnalyzer/pull/450)
* Implement SMA8011: Catch-All Block Without Throw Analyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#449](https://github.com/sator-imaging/MeticulousAnalyzer/pull/449)
* chore: catch analyzer by [@sator-imaging](https://github.com/sator-imaging) in [#451](https://github.com/sator-imaging/MeticulousAnalyzer/pull/451)
* Update CatchAnalyzer documentation for catch-all restrictions by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#452](https://github.com/sator-imaging/MeticulousAnalyzer/pull/452)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.0.0-rc.10...v5.0.0-rc.11


## [5.0.0-rc.10](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.0.0-rc.10) (2026-07-06)

### 🚀 Features
* Add new `catch` analyzer (SMA8010) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#420](https://github.com/sator-imaging/MeticulousAnalyzer/pull/420)
### 📖 Documentation
* docs: reorganize by [@sator-imaging](https://github.com/sator-imaging) in [#440](https://github.com/sator-imaging/MeticulousAnalyzer/pull/440)
* docs: document CatchAnalyzer in Analysis for Code Review (EN/JA/ZH) by [@sator-imaging](https://github.com/sator-imaging) in [#442](https://github.com/sator-imaging/MeticulousAnalyzer/pull/442)
### 📚 Other Changes
* Update InternalNamespaceAccessAnalyzer to report on all locations by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#434](https://github.com/sator-imaging/MeticulousAnalyzer/pull/434)
* refactor: test namespaces by [@sator-imaging](https://github.com/sator-imaging) in [#436](https://github.com/sator-imaging/MeticulousAnalyzer/pull/436)
* Add missing disposable tests for object initializers and composite expressions by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#435](https://github.com/sator-imaging/MeticulousAnalyzer/pull/435)
* chore: global namespace display by [@sator-imaging](https://github.com/sator-imaging) in [#438](https://github.com/sator-imaging/MeticulousAnalyzer/pull/438)
* refactor: tests by [@sator-imaging](https://github.com/sator-imaging) in [#437](https://github.com/sator-imaging/MeticulousAnalyzer/pull/437)
* refactor: suppression comment detection by [@sator-imaging](https://github.com/sator-imaging) in [#439](https://github.com/sator-imaging/MeticulousAnalyzer/pull/439)
* refactor: visible internal checks by [@sator-imaging](https://github.com/sator-imaging) in [#445](https://github.com/sator-imaging/MeticulousAnalyzer/pull/445)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.0.0-rc.9...v5.0.0-rc.10


## [5.0.0-rc.9](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.0.0-rc.9) (2026-06-30)

### 🚀 Features
* perf: remove unnecessary check by [@sator-imaging](https://github.com/sator-imaging) in [#431](https://github.com/sator-imaging/MeticulousAnalyzer/pull/431)
* Exempt generated code from internal namespace access analyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#428](https://github.com/sator-imaging/MeticulousAnalyzer/pull/428)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.0.0-rc.8...v5.0.0-rc.9


## [5.0.0-rc.8](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.0.0-rc.8) (2026-06-29)

### ✨ Bug Fixes
* Fix infinite loop in InternalNamespaceAccessAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#423](https://github.com/sator-imaging/MeticulousAnalyzer/pull/423)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.0.0-rc.7...v5.0.0-rc.8


## [5.0.0-rc.7](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.0.0-rc.7) (2026-06-28)

### 🚀 Features
* Exempt single-argument System namespace methods from SMA8000 by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#412](https://github.com/sator-imaging/MeticulousAnalyzer/pull/412)
* Allow internal access for Core namespaces by [@sator-imaging](https://github.com/sator-imaging) in [#409](https://github.com/sator-imaging/MeticulousAnalyzer/pull/409)
* BurstLinq Performance Optimizations and Concrete Overloads by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#401](https://github.com/sator-imaging/MeticulousAnalyzer/pull/401)
### 📚 Other Changes
* Add DisposableAnalyzer regression coverage for constructor-based coalesce expressions by [@sator-imaging](https://github.com/sator-imaging) with [@Copilot](https://github.com/Copilot) in [#416](https://github.com/sator-imaging/MeticulousAnalyzer/pull/416)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.0.0-rc.6...v5.0.0-rc.7


## [5.0.0-rc.6](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.0.0-rc.6) (2026-06-27)

### 📣 Breaking Changes ⚠
* Configuration update: use enable/disable for boolean settings by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#410](https://github.com/sator-imaging/MeticulousAnalyzer/pull/410)
### 🚀 Features
* feat: add object as an omittable first argument type by [@sator-imaging](https://github.com/sator-imaging) in [#408](https://github.com/sator-imaging/MeticulousAnalyzer/pull/408)
### ✨ Bug Fixes
* Allow yield return in DisposableAnalyzer (SMA0040) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#405](https://github.com/sator-imaging/MeticulousAnalyzer/pull/405)
* fix: internal namespace analyzer nameof member reference fix by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#407](https://github.com/sator-imaging/MeticulousAnalyzer/pull/407)
* Fix SMA0040 false positive with null-coalescing operator by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#404](https://github.com/sator-imaging/MeticulousAnalyzer/pull/404)
### 📚 Other Changes
* Refactor tests to use marker syntax instead of .WithSpan() by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#397](https://github.com/sator-imaging/MeticulousAnalyzer/pull/397)
* Add duck typing tests for DisposableAnalyzer (SMA0040) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#400](https://github.com/sator-imaging/MeticulousAnalyzer/pull/400)
* Emphasize autogenerated warning in DocsGen output by [@sator-imaging](https://github.com/sator-imaging) with [@Copilot](https://github.com/Copilot) in [#411](https://github.com/sator-imaging/MeticulousAnalyzer/pull/411)

### 🎉 New Contributors
* [@sator-imaging](https://github.com/sator-imaging) with [@Copilot](https://github.com/Copilot) made their first contribution in [#411](https://github.com/sator-imaging/MeticulousAnalyzer/pull/411)

**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.0.0-rc.5...v5.0.0-rc.6


## [5.0.0-rc.5](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.0.0-rc.5) (2026-06-21)

### 🚀 Features
* feat: Add SMA7010/SMA7011 System.Reflection usage analyzers by [@sator-ai-dev](https://github.com/sator-ai-dev) in [#374](https://github.com/sator-imaging/MeticulousAnalyzer/pull/374)
* feat: Update ExplicitNumberDeclarationAnalyzer to handle out var and foreach by [@sator-imaging](https://github.com/sator-imaging) in [#391](https://github.com/sator-imaging/MeticulousAnalyzer/pull/391)
* feat: Add SMA0080: internal cross-namespace access analyzer by [@sator-ai-dev](https://github.com/sator-ai-dev) in [#367](https://github.com/sator-imaging/MeticulousAnalyzer/pull/367)
### 📖 Documentation
* docs: simplify by [@sator-imaging](https://github.com/sator-imaging) in [#363](https://github.com/sator-imaging/MeticulousAnalyzer/pull/363)
* Update README table of contents by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#365](https://github.com/sator-imaging/MeticulousAnalyzer/pull/365)
* docs: Update TOC label for RULES.md in README files by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#368](https://github.com/sator-imaging/MeticulousAnalyzer/pull/368)
* Update README toc items by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#369](https://github.com/sator-imaging/MeticulousAnalyzer/pull/369)
### 📚 Other Changes
* Use ToDiagnosticMessageName() instead of .Name in Diagnostic.Create by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#354](https://github.com/sator-imaging/MeticulousAnalyzer/pull/354)
* Add 20 tests to increase analyzer code coverage by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#355](https://github.com/sator-imaging/MeticulousAnalyzer/pull/355)
* feat: complete ToDiagnosticMessageName migration for Diagnostic.Create by [@sator-imaging](https://github.com/sator-imaging) in [#356](https://github.com/sator-imaging/MeticulousAnalyzer/pull/356)
* Include outer type in nested type diagnostic names by [@sator-ai-dev](https://github.com/sator-ai-dev) in [#360](https://github.com/sator-imaging/MeticulousAnalyzer/pull/360)
* feat: use ToDiagnosticMessageName for all remaining Diagnostic.Create symbol args by [@sator-imaging](https://github.com/sator-imaging) in [#361](https://github.com/sator-imaging/MeticulousAnalyzer/pull/361)
* mv: debug->sandbox by [@sator-imaging](https://github.com/sator-imaging) in [#371](https://github.com/sator-imaging/MeticulousAnalyzer/pull/371)
* test: ci events by [@sator-imaging](https://github.com/sator-imaging) in [#377](https://github.com/sator-imaging/MeticulousAnalyzer/pull/377)
* Replace .WithSpan with marker syntax in tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#378](https://github.com/sator-imaging/MeticulousAnalyzer/pull/378)
* Increase test coverage for Core and Resources by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#380](https://github.com/sator-imaging/MeticulousAnalyzer/pull/380)
* Refactor code structure by [@sator-imaging](https://github.com/sator-imaging) in [#384](https://github.com/sator-imaging/MeticulousAnalyzer/pull/384)

### 🎉 New Contributors
* [@sator-ai-dev](https://github.com/sator-ai-dev) made their first contribution in [#360](https://github.com/sator-imaging/MeticulousAnalyzer/pull/360)

**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.0.0-rc.4...v5.0.0-rc.5


## [5.0.0-rc.4](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.0.0-rc.4) (2026-06-01)

### 🚀 Features
* Add cross-file static initialization tests by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#337](https://github.com/sator-imaging/MeticulousAnalyzer/pull/337)
* feat: add params support to named argument analysis and codefix by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#345](https://github.com/sator-imaging/MeticulousAnalyzer/pull/345)
* feat: add ToDiagnosticMessageName helper for generic type display by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#350](https://github.com/sator-imaging/MeticulousAnalyzer/pull/350)
### ✨ Bug Fixes
* fix(codefix): preserve separator trivia in EnumObfuscationCodeFixProvider by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#347](https://github.com/sator-imaging/MeticulousAnalyzer/pull/347)
* fix: add SMA0032 suppress info and clean up Description strings by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#351](https://github.com/sator-imaging/MeticulousAnalyzer/pull/351)
### 📖 Documentation
* docs: add test conventions README by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#340](https://github.com/sator-imaging/MeticulousAnalyzer/pull/340)
### 📚 Other Changes
* Align First() exceptions to ImmutableArray with DoesNotReturn throw helper by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#322](https://github.com/sator-imaging/MeticulousAnalyzer/pull/322)
* Increase branch coverage to >= 80% with 60 new tests by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#324](https://github.com/sator-imaging/MeticulousAnalyzer/pull/324)
* Targeted branch coverage tests for DisposableAnalyzer by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#326](https://github.com/sator-imaging/MeticulousAnalyzer/pull/326)
* Remove using System.Linq from source files by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#323](https://github.com/sator-imaging/MeticulousAnalyzer/pull/323)
* Rename config-related test methods to *_Config_* convention by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#327](https://github.com/sator-imaging/MeticulousAnalyzer/pull/327)
* Reorganize config tests into ConfigTest_ files by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#329](https://github.com/sator-imaging/MeticulousAnalyzer/pull/329)
* test: add ResourceTest for coverage (no reflection) by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#331](https://github.com/sator-imaging/MeticulousAnalyzer/pull/331)
* Add BurstLinq benchmark using BenchmarkDotNet by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#328](https://github.com/sator-imaging/MeticulousAnalyzer/pull/328)
* Add CoreTest.cs to increase Core.cs coverage by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#332](https://github.com/sator-imaging/MeticulousAnalyzer/pull/332)
* test: add missing EnumAnalyzer tests from sandbox/EnumSandbox.cs by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#335](https://github.com/sator-imaging/MeticulousAnalyzer/pull/335)
* Add missing DisposableAnalyzer tests from sandbox/DisposableSandbox.cs by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#336](https://github.com/sator-imaging/MeticulousAnalyzer/pull/336)
* Update BurstLinqBenchmark to multi-target net10.0 and net5.0 by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#334](https://github.com/sator-imaging/MeticulousAnalyzer/pull/334)
* perf: linq by [@sator-imaging](https://github.com/sator-imaging) in [#338](https://github.com/sator-imaging/MeticulousAnalyzer/pull/338)
* BurstLinq: add ICollection<T>.Contains fast path by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#341](https://github.com/sator-imaging/MeticulousAnalyzer/pull/341)
* perf: add benchmark for Linq_Where.ToImmutableArray by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#339](https://github.com/sator-imaging/MeticulousAnalyzer/pull/339)
* BurstLinq: use ICollection<T>.CopyTo in ToArray by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#343](https://github.com/sator-imaging/MeticulousAnalyzer/pull/343)
* test: add cast-and-forget tests for (new Disposable()) as object by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#344](https://github.com/sator-imaging/MeticulousAnalyzer/pull/344)
* docs: update FixAllTest conventions in test/README.md by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#346](https://github.com/sator-imaging/MeticulousAnalyzer/pull/346)
* Update diagnostic messages: tone, suppression help, cleanup by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#349](https://github.com/sator-imaging/MeticulousAnalyzer/pull/349)
* Rename Rule_ and RuleId_ fields to reflect actual targets by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#348](https://github.com/sator-imaging/MeticulousAnalyzer/pull/348)
* Remove xml docs to avoid unnecessary diffs by [@sator-imaging](https://github.com/sator-imaging) in [#352](https://github.com/sator-imaging/MeticulousAnalyzer/pull/352)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.0.0-rc.3...v5.0.0-rc.4


## [5.0.0-rc.3](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.0.0-rc.3) (2026-05-29)

### 🚀 Features
* Test coverage phase 3: NullSuppressionAnalyzer tests by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#316](https://github.com/sator-imaging/MeticulousAnalyzer/pull/316)
### 📚 Other Changes
* test: add missing enum analyzer tests (phase 3.2) by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#313](https://github.com/sator-imaging/MeticulousAnalyzer/pull/313)
* test: increase LambdaAnalyzer coverage (SMA7000/7001/7002) by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#314](https://github.com/sator-imaging/MeticulousAnalyzer/pull/314)
* test: increase TaskAnalyzer coverage (phase 2) by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#315](https://github.com/sator-imaging/MeticulousAnalyzer/pull/315)
* Add comprehensive BurstLinq unit tests by [@kiro-agent](https://github.com/kiro-agent)[bot] in [#317](https://github.com/sator-imaging/MeticulousAnalyzer/pull/317)

### New Contributors
* [@kiro-agent](https://github.com/kiro-agent)[bot] made their first contribution in [#313](https://github.com/sator-imaging/MeticulousAnalyzer/pull/313)

**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.0.0-rc.2...v5.0.0-rc.3


## [5.0.0-rc.2](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.0.0-rc.2) (2026-05-29)

### 🚀 Features
* feat: relax SMA8000 by [@sator-imaging](https://github.com/sator-imaging) in [#310](https://github.com/sator-imaging/MeticulousAnalyzer/pull/310)
* feat: remove VisualBasic things by [@sator-imaging](https://github.com/sator-imaging) in [#311](https://github.com/sator-imaging/MeticulousAnalyzer/pull/311)
### ✨ Bug Fixes
* fix: lol by [@sator-imaging](https://github.com/sator-imaging) in [#309](https://github.com/sator-imaging/MeticulousAnalyzer/pull/309)
### 📚 Other Changes
* Update test method naming convention by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#306](https://github.com/sator-imaging/MeticulousAnalyzer/pull/306)
* Refactor test naming convention to {RuleId}_{Name}Tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#307](https://github.com/sator-imaging/MeticulousAnalyzer/pull/307)
* Update analyzer configuration documentation in READMEs by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#308](https://github.com/sator-imaging/MeticulousAnalyzer/pull/308)
* Implement missing SMA004* tests and fix test suite structure by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#312](https://github.com/sator-imaging/MeticulousAnalyzer/pull/312)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v5.0.0-rc.1...v5.0.0-rc.2


## [5.0.0-rc.1](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v5.0.0-rc.1) (2026-05-28)

### 📣 Breaking Changes
* feat!: AI created icon is refined by AI by [@sator-imaging](https://github.com/sator-imaging) in [#302](https://github.com/sator-imaging/MeticulousAnalyzer/pull/302)
### ✨ Bug Fixes
* fix: suppression comment for untracked cast by [@sator-imaging](https://github.com/sator-imaging) in [#301](https://github.com/sator-imaging/MeticulousAnalyzer/pull/301)
### 📚 Other Changes
* refactor: DocsGen is now file-based app by [@sator-imaging](https://github.com/sator-imaging) in [#298](https://github.com/sator-imaging/MeticulousAnalyzer/pull/298)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v4.6.0-rc.13...v5.0.0-rc.1


## [4.6.0-rc.13](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v4.6.0-rc.13) (2026-05-27)

### 📚 Other Changes
* Test Update phase 2.1: Reorganize SMA000* tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#283](https://github.com/sator-imaging/MeticulousAnalyzer/pull/283)
* Reorganize SMA001* Analyzer Tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#284](https://github.com/sator-imaging/MeticulousAnalyzer/pull/284)
* Reorganize SMA002* Enum Tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#285](https://github.com/sator-imaging/MeticulousAnalyzer/pull/285)
* Test Update Phase 2.4: Reorganize SMA003* Tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#286](https://github.com/sator-imaging/MeticulousAnalyzer/pull/286)
* Reorganize SMA004* Tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#287](https://github.com/sator-imaging/MeticulousAnalyzer/pull/287)
* Reorganize SMA005* tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#288](https://github.com/sator-imaging/MeticulousAnalyzer/pull/288)
* Test Update phase 2.7 (SMA006*) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#289](https://github.com/sator-imaging/MeticulousAnalyzer/pull/289)
* Refactor FixAllTests by [@sator-imaging](https://github.com/sator-imaging) in [#290](https://github.com/sator-imaging/MeticulousAnalyzer/pull/290)
* Reorganize SMA007* tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#292](https://github.com/sator-imaging/MeticulousAnalyzer/pull/292)
* Test Reorganization Phase 2.9 (SMA700*) by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#293](https://github.com/sator-imaging/MeticulousAnalyzer/pull/293)
* Reorganize SMA800* Test Files by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#291](https://github.com/sator-imaging/MeticulousAnalyzer/pull/291)
* refactor: reorganize folders by [@sator-imaging](https://github.com/sator-imaging) in [#294](https://github.com/sator-imaging/MeticulousAnalyzer/pull/294)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v4.6.0-rc.12...v4.6.0-rc.13


## [4.6.0-rc.12](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v4.6.0-rc.12) (2026-05-27)

### 📚 Other Changes
* Rename test methods to follow standard pattern by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#273](https://github.com/sator-imaging/MeticulousAnalyzer/pull/273)
* chore: remove AssemblyInfo.cs by [@sator-imaging](https://github.com/sator-imaging) in [#278](https://github.com/sator-imaging/MeticulousAnalyzer/pull/278)
* Update README Table of Contents to align with implementation by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#277](https://github.com/sator-imaging/MeticulousAnalyzer/pull/277)
* refactor: massive csproj update by [@sator-imaging](https://github.com/sator-imaging) in [#279](https://github.com/sator-imaging/MeticulousAnalyzer/pull/279)
* Test Update Phase 1.5: Renaming and Duplicate Removal by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#275](https://github.com/sator-imaging/MeticulousAnalyzer/pull/275)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v4.6.0-rc.11...v4.6.0-rc.12


## [4.6.0-rc.11](https://github.com/sator-imaging/MeticulousAnalyzer/releases/tag/v4.6.0-rc.11) (2026-05-27)

### ✨ Breaking Changes
* feat!: drop `.vsix` support by [@sator-imaging](https://github.com/sator-imaging) in [#271](https://github.com/sator-imaging/MeticulousAnalyzer/pull/271)
### 🚀 Features
* feat(disposable): massive refactor by [@sator-imaging](https://github.com/sator-imaging) in [#248](https://github.com/sator-imaging/MeticulousAnalyzer/pull/248)
* feat: coding assistance diagnostics by [@sator-imaging](https://github.com/sator-imaging) in [#262](https://github.com/sator-imaging/MeticulousAnalyzer/pull/262)
* feat: Allow Math and Mathf in SMA8000 analysis by [@sator-imaging](https://github.com/sator-imaging) in [#267](https://github.com/sator-imaging/MeticulousAnalyzer/pull/267)
* Expand LambdaAnalyzer delegate support and add async tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#265](https://github.com/sator-imaging/MeticulousAnalyzer/pull/265)
### 🧹 Bug Fixes
* Fix: Task discard is not recognized by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#239](https://github.com/sator-imaging/MeticulousAnalyzer/pull/239)
* Fix keyword handling and trivia preservation in LambdaStaticCodeFixProvider by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#264](https://github.com/sator-imaging/MeticulousAnalyzer/pull/264)
### 📖 Documentation
* Update SMA8002 TIP block and resx strings by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#243](https://github.com/sator-imaging/MeticulousAnalyzer/pull/243)
### 📚 Other Changes
* style by [@sator-imaging](https://github.com/sator-imaging) in [#240](https://github.com/sator-imaging/MeticulousAnalyzer/pull/240)
* Update Null suppression diagnostic message and documentation by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#241](https://github.com/sator-imaging/MeticulousAnalyzer/pull/241)
* Update EnumAnalyzer and comment suppression logic by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#242](https://github.com/sator-imaging/MeticulousAnalyzer/pull/242)
* refactor: DocsGen by [@sator-imaging](https://github.com/sator-imaging) in [#249](https://github.com/sator-imaging/MeticulousAnalyzer/pull/249)
* refactor: AnalyzerSandbox by [@sator-imaging](https://github.com/sator-imaging) in [#250](https://github.com/sator-imaging/MeticulousAnalyzer/pull/250)
* Add Fix All emulation tests by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#256](https://github.com/sator-imaging/MeticulousAnalyzer/pull/256)
* Add DisposableAnalyzer foreach tests and fix enumerator false positives by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#258](https://github.com/sator-imaging/MeticulousAnalyzer/pull/258)
* test: fix xplat problem by [@sator-imaging](https://github.com/sator-imaging) in [#268](https://github.com/sator-imaging/MeticulousAnalyzer/pull/268)
* Update FixAll tests with leading and trailing trivia by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#270](https://github.com/sator-imaging/MeticulousAnalyzer/pull/270)
* Add FixAllTest for LambdaAnalyzer by [@google-labs-jules](https://github.com/google-labs-jules)[bot] in [#269](https://github.com/sator-imaging/MeticulousAnalyzer/pull/269)


**Full Changelog**: https://github.com/sator-imaging/MeticulousAnalyzer/compare/v4.6.0-rc.10...v4.6.0-rc.11
