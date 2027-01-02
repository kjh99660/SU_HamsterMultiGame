using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace Assets.Scripts
{
    // 저장한 게임(P-136, P-181, SYS-09 60번). 방장의 컴퓨터에 하나만 있다. 쉬는 시간(점심시간, 퇴근 시간)이 시작될 때 판 전체를 쓰고, 퇴근 버스가 떠나면 지운다.
    // 파일: 머리말(시작 화면에 보여 줄 것) + gzip으로 묶은 판 상태(SimStateCodec Tagged). 빌드가 바뀌어도 읽는다.
    // 옆에 새로 쓴 뒤 바꿔치기하므로, 쓰다가 꺼져도 앞의 저장이 남는다.
    public static class GameSave
    {
        private const string _magic = "HAMSTER_SAVE_1";   // 머리말의 모양을 바꾸면 번호를 올린다. 옛 파일은 없는 것으로 본다

        public static string FilePath => Path.Combine(Application.persistentDataPath, "game.sav");

        // 저장한 게임이 없거나 읽을 수 없으면 null
        public static GameSaveInfo Peek() => Peek(FilePath);

        public static GameSaveInfo Peek(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                using (var reader = new BinaryReader(File.OpenRead(path), Encoding.UTF8)) return ReadInfo(reader);
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static bool Write(GameState state) => Write(FilePath, state);

        public static bool Write(string path, GameState state)
        {
            string fresh = path + ".new";
            try
            {
                var body = new SimStateCodec(SimStateFormat.Tagged).Write(state);
                using (var file = File.Create(fresh))
                {
                    using (var writer = new BinaryWriter(file, Encoding.UTF8, true))
                    {
                        writer.Write(_magic);
                        writer.Write(DateTime.UtcNow.Ticks);
                        writer.Write(state.Shift.Number);
                        writer.Write(state.TeamSeeds);
                        writer.Write(state.PlayerCount);
                        writer.Write(state.Shift.Leaving);
                        writer.Write(state.Shift.Lunch);
                        writer.Write(body.Length);
                    }
                    using (var zip = new GZipStream(file, System.IO.Compression.CompressionLevel.Fastest, true)) zip.Write(body, 0, body.Length);
                    file.Flush(true);
                }
                if (File.Exists(path)) File.Replace(fresh, path, null);
                else File.Move(fresh, path);
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("게임을 저장하지 못했습니다: " + error.Message);
                return false;
            }
        }

        // 저장한 판. 깨졌거나 지금 게임과 맞지 않으면 null이다. 파일은 그대로 둔다.
        public static GameState Read(int seed, WorkTuning tuning) => Read(FilePath, seed, tuning);

        public static GameState Read(string path, int seed, WorkTuning tuning)
        {
            try
            {
                byte[] body;
                using (var file = File.OpenRead(path))
                {
                    int length;
                    using (var reader = new BinaryReader(file, Encoding.UTF8, true))
                    {
                        if (ReadInfo(reader) == null) return null;
                        length = reader.ReadInt32();
                    }
                    if (length <= 0 || length > 1 << 26) return null;
                    body = new byte[length];
                    using (var zip = new GZipStream(file, CompressionMode.Decompress))
                    {
                        int got = 0;
                        while (got < length)
                        {
                            int more = zip.Read(body, got, length - got);
                            if (more <= 0) return null;   // 잘린 파일
                            got += more;
                        }
                    }
                }
                var state = new SimStateCodec(SimStateFormat.Tagged).Read(body);
                return Fits(state, new GameSim(1, seed, tuning).State) ? state : null;
            }
            catch (Exception error)
            {
                Debug.LogWarning("저장한 게임을 읽지 못했습니다: " + error.Message);
                return null;
            }
        }

        // 자리의 수가 지금 맵과 같은지. 다르면 규칙이 없는 자리를 읽다 멈춘다. 도우미의 사물함이 없던 저장은 GameSim.Resume이 채운다.
        private static bool Fits(GameState saved, GameState now) =>
            saved != null && saved.Shift != null && saved.Random != null && saved.Shift.Phase == ShiftPhase.Break && saved.Seed == now.Seed && saved.Players.Count > 0 && saved.Players.Count <= GameSim.DefaultMaxPlayers
            && saved.Workers.Count > WorkMap.SmokerSpots.Length && saved.Vendors.Count == now.Vendors.Count && (saved.Lockers.Count == now.Lockers.Count || saved.Lockers.Count == WorkMap.LockerCount) && saved.Table.Count >= now.Table.Count && saved.Table.Count <= WorkMap.TableSlots && saved.Cars.Count == now.Cars.Count;

        public static void Delete() => Delete(FilePath);

        public static void Delete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception error)
            {
                Debug.LogWarning("저장한 게임을 지우지 못했습니다: " + error.Message);
            }
        }

        private static GameSaveInfo ReadInfo(BinaryReader reader)
        {
            if (reader.ReadString() != _magic) return null;
            return new GameSaveInfo
            {
                SavedAt = new DateTime(reader.ReadInt64(), DateTimeKind.Utc).ToLocalTime(), Shift = reader.ReadInt32(), Seeds = reader.ReadInt32(), Players = reader.ReadInt32(),
                Leaving = reader.ReadBoolean(), Lunch = reader.ReadBoolean(),
            };
        }
    }
}
