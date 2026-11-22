# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.1.6] - 2026-11-22

### Added
- added android build

### Fixed
- fixed touch events for mobile

## [0.1.5] - 2026-11-22

### Fixed

- tap responsiveness

### Removed

- extra sound on mouse-up/click-up

## [0.1.4] - 2026-11-21

### Added

- added more themes

### Changed

- update level and gold ramp formula
- update ui layouts

### Fixed

- fixed duplicate sfx
- fixed button styling

## [0.1.3] - 2026-11-21

### Added

- settings menu
- edit button to move components
- fade transition

### Changed

- beam textured look
- text ui

## [0.1.2] - 2026-11-15

### Added

- shop tab to change themes
- updated color wiring

## [0.1.1] - 2026-11-14

### Added

- tab 2 - shop to add buffs
- tab 3 - permanent buffs with carousel style

## [0.1.0] - 2026-11-14

### Added

- Core mobile clicker game loop with multiplier and passive income generation.
- Juicy tactile UI feedback system including squash/stretch animations, spring physics, and haptic pulses.
- Procedural particle bursts and floating score indicator pooling for zero-allocation performance.
- Dynamic card hand management system (`CardHandController`, `HandCardUI`, `CardSlotManager`) with slot snaps and drag interactions.
- Tactile tab navigation controller (`TactileTabController`) and spammable bulk upgrade system (`SpammableBuyController`).
- Comprehensive audio manager (`JuicyAudioManager`) with pitch randomization and clip pooling.
- Mobile safe area fitter (`SafeAreaFitter`) supporting notch and home-indicator cutouts.
- WebGL responsive export configuration with Brotli compression.
