# tsg_pp

The pp counter in TSG lazer shows the same pp as the server, so it is counted by the same library:
[akatsuki-pp](https://github.com/osuAkatsuki/akatsuki-pp-rs) (MIT), here behind three C functions.

Built files are in `osu.Desktop/native`, so the client builds without Rust. After a change here:

    ./build.sh

It needs Rust with the target `x86_64-pc-windows-gnu`, `cargo-zigbuild` and `zig`.
