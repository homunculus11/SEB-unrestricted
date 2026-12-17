# SEB-unrestricted

This private repository preserves the complete `SEB-Unrestricted-Desktop` folder from the Desktop. The `seb-win-refactoring` directory contains a browsable copy of the modified application source, and `SebDesktopLauncher.cs` is the launcher source.

The full original folder, including its nested Git repository, built binaries, Moodle installation, database/runtime files, and configuration, is stored as a compressed tar archive split into Git LFS parts under `archives/`. The archive may contain credentials and private keys. Keep this repository private and limit access to trusted collaborators.

To restore the complete folder after cloning with Git LFS installed, run `python restore_archive.py` from the repository root. The script verifies each part and the complete archive before extracting it. Do not start the restored Moodle database until its state has been checked, because the snapshot was made from a local runtime folder.
