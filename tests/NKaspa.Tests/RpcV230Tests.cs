using System.Buffers.Binary;
using System.Text.Json;
using NKaspa.RPC;
using Xunit;

namespace NKaspa.Tests
{
    /// <summary>
    /// Wire-format and client tests for rusty-kaspa v2.3.0 RPCs:
    /// getUtxosByAddressesV2 (op 154), getUtxosByCovenantIds (op 155),
    /// and getTransactionsByAcceptingBlock (op 156).
    /// Covers both JSON wRPC and Borsh wRPC, pagination cursors, optional filters,
    /// v1/v2 Borsh struct versions, and error/boundary validation.
    /// </summary>
    public class RpcV230Tests
    {
        private static readonly string MainnetAddr = new KaspaPubKeyAddress(Fill32(0x11), Network.Mainnet).ToString();
        private static readonly string TestnetAddr = new KaspaPubKeyAddress(Fill32(0x22), Network.Testnet).ToString();
        private static readonly uint256 HashA = new uint256(Fill32(0xaa));
        private static readonly uint256 HashB = new uint256(Fill32(0xbb));
        private static readonly uint256 CovenantId1 = new uint256(Fill32(0xcd));
        private static readonly ScriptPubKey SampleScript = new ScriptPubKey(0, new byte[] { 0x51 });

        private static byte[] Fill32(byte value)
        {
            var bytes = new byte[32];
            for (var i = 0; i < 32; i++)
            {
                bytes[i] = value;
            }

            return bytes;
        }

        [Fact]
        public async Task Json_getUtxosByAddressesV2_roundtrips_filters_cursor_and_terminal_page()
        {
            var channel = new ScriptedJsonChannel();
            var client = new KaspaWrpcJsonClient(channel);
            string? capturedParams = null;

            channel.Handler = request =>
            {
                using var doc = JsonDocument.Parse(request);
                var id = doc.RootElement.GetProperty("id").GetInt64();
                Assert.Equal("getUtxosByAddressesV2", doc.RootElement.GetProperty("method").GetString());
                capturedParams = doc.RootElement.GetProperty("params").GetRawText();

                var hasCursor = doc.RootElement.GetProperty("params").GetProperty("cursor").ValueKind != JsonValueKind.Null;
                if (!hasCursor)
                {
                    return "{\"id\":" + id + ",\"method\":\"getUtxosByAddressesV2\",\"params\":{" +
                        "\"entries\":[{\"address\":\"" + MainnetAddr + "\",\"outpoint\":{\"transactionId\":\"" + HashA + "\",\"index\":2}," +
                        "\"utxoEntry\":{\"amount\":123456,\"scriptPublicKey\":\"000051\",\"blockDaaScore\":500,\"isCoinbase\":false,\"covenantId\":\"" + CovenantId1 + "\"}}]," +
                        "\"nextCursor\":{\"startAddress\":\"" + MainnetAddr + "\",\"startDaaScore\":500,\"startOutpoint\":{\"transactionId\":\"" + HashA + "\",\"index\":3}}" +
                        "}}";
                }

                return "{\"id\":" + id + ",\"method\":\"getUtxosByAddressesV2\",\"params\":{\"entries\":[],\"nextCursor\":null}}";
            };

            var page1 = await client.GetUtxosByAddressesV2Async(
                new[] { MainnetAddr },
                fromDaaScore: 100,
                toDaaScore: 1000,
                cursor: null,
                limit: 50);

            Assert.NotNull(capturedParams);
            using (var p1 = JsonDocument.Parse(capturedParams!))
            {
                Assert.Equal(MainnetAddr, p1.RootElement.GetProperty("addresses")[0].GetString());
                Assert.Equal(100UL, p1.RootElement.GetProperty("fromDaaScore").GetUInt64());
                Assert.Equal(1000UL, p1.RootElement.GetProperty("toDaaScore").GetUInt64());
                Assert.Equal(JsonValueKind.Null, p1.RootElement.GetProperty("cursor").ValueKind);
                Assert.Equal(50UL, p1.RootElement.GetProperty("limit").GetUInt64());
            }

            Assert.Single(page1.Entries);
            Assert.Equal(MainnetAddr, page1.Entries[0].Address);
            Assert.Equal(HashA, page1.Entries[0].Outpoint.TransactionId);
            Assert.Equal(2u, page1.Entries[0].Outpoint.Index);
            Assert.Equal(123456UL, page1.Entries[0].Entry.Amount.Sompi);
            Assert.Equal(500UL, page1.Entries[0].Entry.BlockDaaScore);
            Assert.Equal(CovenantId1, page1.Entries[0].Entry.CovenantId);
            Assert.NotNull(page1.NextCursor);
            Assert.Equal(MainnetAddr, page1.NextCursor!.StartAddress);
            Assert.Equal(500UL, page1.NextCursor.StartDaaScore);
            Assert.Equal(3u, page1.NextCursor.StartOutpoint!.Index);

            var page2 = await client.GetUtxosByAddressesV2Async(
                new[] { MainnetAddr },
                fromDaaScore: 100,
                toDaaScore: 1000,
                cursor: page1.NextCursor,
                limit: 50);

            using (var p2 = JsonDocument.Parse(capturedParams!))
            {
                var cur = p2.RootElement.GetProperty("cursor");
                Assert.Equal(MainnetAddr, cur.GetProperty("startAddress").GetString());
                Assert.Equal(500UL, cur.GetProperty("startDaaScore").GetUInt64());
                Assert.Equal(HashA.ToString(), cur.GetProperty("startOutpoint").GetProperty("transactionId").GetString());
                Assert.Equal(3u, cur.GetProperty("startOutpoint").GetProperty("index").GetUInt32());
            }

            Assert.Empty(page2.Entries);
            Assert.Null(page2.NextCursor);
        }

        [Fact]
        public async Task Json_getUtxosByCovenantIds_roundtrips_filters_null_address_and_cursor()
        {
            var channel = new ScriptedJsonChannel();
            var client = new KaspaWrpcJsonClient(channel);
            string? capturedParams = null;

            channel.Handler = request =>
            {
                using var doc = JsonDocument.Parse(request);
                var id = doc.RootElement.GetProperty("id").GetInt64();
                Assert.Equal("getUtxosByCovenantIds", doc.RootElement.GetProperty("method").GetString());
                capturedParams = doc.RootElement.GetProperty("params").GetRawText();

                return "{\"id\":" + id + ",\"method\":\"getUtxosByCovenantIds\",\"params\":{" +
                    "\"entries\":[{\"address\":null,\"outpoint\":{\"transactionId\":\"" + HashB + "\",\"index\":1}," +
                    "\"utxoEntry\":{\"amount\":777,\"scriptPublicKey\":\"000051\",\"blockDaaScore\":900,\"isCoinbase\":false,\"covenantId\":\"" + CovenantId1 + "\"}}]," +
                    "\"nextCursor\":{\"startCovenantId\":\"" + CovenantId1 + "\",\"startDaaScore\":900,\"startScriptPublicKey\":\"000051\",\"startOutpoint\":{\"transactionId\":\"" + HashB + "\",\"index\":2}}" +
                    "}}";
            };

            var inputCursor = new RpcUtxosByCovenantIdsCursor(CovenantId1, 800, SampleScript, new OutPoint(HashA, 0));
            var page = await client.GetUtxosByCovenantIdsAsync(
                new[] { CovenantId1 },
                scriptPublicKeys: new[] { SampleScript },
                fromDaaScore: 10,
                toDaaScore: 2000,
                cursor: inputCursor,
                budget: 500);

            using (var p = JsonDocument.Parse(capturedParams!))
            {
                Assert.Equal(CovenantId1.ToString(), p.RootElement.GetProperty("covenantIds")[0].GetString());
                Assert.Equal("000051", p.RootElement.GetProperty("scriptPublicKeys")[0].GetString());
                Assert.Equal(10UL, p.RootElement.GetProperty("fromDaaScore").GetUInt64());
                Assert.Equal(2000UL, p.RootElement.GetProperty("toDaaScore").GetUInt64());
                Assert.Equal(500UL, p.RootElement.GetProperty("budget").GetUInt64());
                var cur = p.RootElement.GetProperty("cursor");
                Assert.Equal(CovenantId1.ToString(), cur.GetProperty("startCovenantId").GetString());
                Assert.Equal(800UL, cur.GetProperty("startDaaScore").GetUInt64());
                Assert.Equal("000051", cur.GetProperty("startScriptPublicKey").GetString());
                Assert.Equal(HashA.ToString(), cur.GetProperty("startOutpoint").GetProperty("transactionId").GetString());
            }

            Assert.Single(page.Entries);
            Assert.Equal(string.Empty, page.Entries[0].Address);
            Assert.Equal(CovenantId1, page.Entries[0].Entry.CovenantId);
            Assert.NotNull(page.NextCursor);
            Assert.Equal(CovenantId1, page.NextCursor!.StartCovenantId);
            Assert.Equal(900UL, page.NextCursor.StartDaaScore);
            Assert.Equal(new byte[] { 0x51 }, page.NextCursor.StartScriptPublicKey.Script);
            Assert.Equal(2u, page.NextCursor.StartOutpoint.Index);
        }

        [Fact]
        public async Task Json_getTransactionsByAcceptingBlock_supports_hash_and_daa_score_and_optional_fields()
        {
            var channel = new ScriptedJsonChannel();
            var client = new KaspaWrpcJsonClient(channel);
            var captured = new List<string>();

            channel.Handler = request =>
            {
                using var doc = JsonDocument.Parse(request);
                var id = doc.RootElement.GetProperty("id").GetInt64();
                Assert.Equal("getTransactionsByAcceptingBlock", doc.RootElement.GetProperty("method").GetString());
                captured.Add(doc.RootElement.GetProperty("params").GetRawText());

                if (captured.Count == 1)
                {
                    return "{\"id\":" + id + ",\"method\":\"getTransactionsByAcceptingBlock\",\"params\":{\"transactions\":[{" +
                        "\"version\":1," +
                        "\"inputs\":[{\"previousOutpoint\":{\"transactionId\":\"" + HashA + "\",\"index\":0},\"signatureScript\":\"deadbeef\",\"sequence\":42,\"sigOpCount\":1,\"computeBudget\":12," +
                        "\"verboseData\":{\"utxoEntry\":{\"amount\":12345,\"scriptPublicKey\":\"000051\",\"blockDaaScore\":100,\"isCoinbase\":false,\"covenantId\":\"" + CovenantId1 + "\"," +
                        "\"verboseData\":{\"scriptPublicKeyType\":\"ScriptHash\",\"scriptPublicKeyAddress\":\"" + MainnetAddr + "\"}}}}]," +
                        "\"outputs\":[{\"value\":10000,\"scriptPublicKey\":\"000051\",\"covenant\":{\"authorizingInput\":0,\"covenantId\":\"" + CovenantId1 + "\"}," +
                        "\"verboseData\":{\"scriptPublicKeyType\":\"PubKey\",\"scriptPublicKeyAddress\":\"" + TestnetAddr + "\"}}]," +
                        "\"lockTime\":7,\"subnetworkId\":\"0000000000000000000000000000000000000000\",\"gas\":0,\"payload\":\"cafe\",\"storageMass\":2500," +
                        "\"verboseData\":{\"transactionId\":\"" + HashB + "\",\"hash\":\"" + HashA + "\",\"computeMass\":1500,\"blockHash\":null,\"blockTime\":null}" +
                        "}]}}";
                }

                // Second response tests all-null optional fields + deprecated mass fallback
                return "{\"id\":" + id + ",\"method\":\"getTransactionsByAcceptingBlock\",\"params\":{\"transactions\":[{" +
                    "\"version\":null,\"inputs\":[],\"outputs\":[],\"lockTime\":null,\"subnetworkId\":null,\"gas\":null,\"payload\":null,\"storageMass\":null,\"mass\":333,\"verboseData\":null" +
                    "}]}}";
            };

            var byHash = await client.GetTransactionsByAcceptingBlockAsync(RpcAcceptingBlock.FromHash(HashA), new[] { HashB });
            var byDaa = await client.GetTransactionsByAcceptingBlockAsync(RpcAcceptingBlock.FromDaaScore(ulong.MaxValue), new[] { HashB });

            using (var p1 = JsonDocument.Parse(captured[0]))
            {
                var ab = p1.RootElement.GetProperty("acceptingBlock");
                Assert.Equal(HashA.ToString(), ab.GetProperty("hash").GetString());
                Assert.False(ab.TryGetProperty("daaScore", out _));
                Assert.Equal(HashB.ToString(), p1.RootElement.GetProperty("transactionIds")[0].GetString());
            }

            using (var p2 = JsonDocument.Parse(captured[1]))
            {
                var ab = p2.RootElement.GetProperty("acceptingBlock");
                Assert.Equal(ulong.MaxValue, ab.GetProperty("daaScore").GetUInt64());
                Assert.False(ab.TryGetProperty("hash", out _));
            }

            var tx = Assert.Single(byHash);
            Assert.Equal((ushort)1, tx.Version);
            Assert.Equal(7UL, tx.LockTime);
            Assert.Equal(SubnetworkId.Native, tx.SubnetworkId);
            Assert.Equal(new byte[] { 0xca, 0xfe }, tx.Payload);
            Assert.Equal(2500UL, tx.StorageMass);
            Assert.Equal(HashB, tx.VerboseData!.TransactionId);
            Assert.Equal(1500UL, tx.VerboseData.ComputeMass);
            Assert.Null(tx.VerboseData.BlockHash);

            var inp = Assert.Single(tx.Inputs);
            Assert.Equal(HashA, inp.PreviousOutpoint!.TransactionId);
            Assert.Equal(0u, inp.PreviousOutpoint.Index);
            Assert.Equal(new byte[] { 0xde, 0xad, 0xbe, 0xef }, inp.SignatureScript);
            Assert.Equal(42UL, inp.Sequence);
            Assert.Equal((byte)1, inp.SigOpCount);
            Assert.Equal((ushort)12, inp.ComputeBudget);
            Assert.Equal(12345UL, inp.VerboseData!.UtxoEntry!.Amount);
            Assert.Equal(CovenantId1, inp.VerboseData.UtxoEntry.CovenantId);
            Assert.Equal(RpcScriptClass.ScriptHash, inp.VerboseData.UtxoEntry.VerboseData!.ScriptPublicKeyType);
            Assert.Equal(MainnetAddr, inp.VerboseData.UtxoEntry.VerboseData.ScriptPublicKeyAddress);

            var outp = Assert.Single(tx.Outputs);
            Assert.Equal(10000UL, outp.Value);
            Assert.Equal(CovenantId1, outp.Covenant!.CovenantId);
            Assert.Equal((ushort)0, outp.Covenant.AuthorizingInput);
            Assert.Equal(RpcScriptClass.PubKey, outp.VerboseData!.ScriptPublicKeyType);
            Assert.Equal(TestnetAddr, outp.VerboseData.ScriptPublicKeyAddress);

            var tx2 = Assert.Single(byDaa);
            Assert.Null(tx2.Version);
            Assert.Null(tx2.Payload);
            Assert.Equal(333UL, tx2.StorageMass);
            Assert.Null(tx2.VerboseData);
        }

        [Fact]
        public async Task Borsh_getUtxosByAddressesV2_uses_op_154_and_exact_store_vs_serialize_cursor_layout()
        {
            var channel = new ScriptedBorshChannel();
            var client = new KaspaWrpcBorshClient(channel);
            byte[]? capturedFrame = null;

            channel.Handler = requestFrame =>
            {
                capturedFrame = requestFrame;
                var id = ReadReqId(requestFrame);
                var op = ReadReqOp(requestFrame);
                Assert.Equal((byte)154, op);

                // Build GetUtxosByAddressesV2Response using rusty-kaspa v2.3.0 Serializer layout
                var resp = new RawWriter();
                resp.U16(1);
                resp.Payload(list =>
                {
                    list.U32(1);
                    list.Payload(row => WriteUtxoRow(row, MainnetAddr, new OutPoint(HashA, 4), 99999, SampleScript, 700, false, CovenantId1));
                });
                resp.Payload(opt =>
                {
                    opt.U8(1);
                    opt.Payload(cur =>
                    {
                        cur.U8(1); // Serializer version
                        cur.U8(1);
                        WriteAddress(cur, TestnetAddr);
                        cur.U64(701);
                        cur.Payload(opOpt =>
                        {
                            opOpt.U8(1);
                            opOpt.Payload(opInner =>
                            {
                                opInner.U8(1); // Outpoint Serializer version
                                opInner.Raw(HashB.ToBytes());
                                opInner.U32(5);
                            });
                        });
                    });
                });
                return OkFrame(id, op, resp.ToArray());
            };

            var reqCursor = new RpcUtxosByAddressesCursor(MainnetAddr, 500, new OutPoint(HashA, 2));
            var page = await client.GetUtxosByAddressesV2Async(
                new[] { MainnetAddr },
                fromDaaScore: 100,
                toDaaScore: 2000,
                cursor: reqCursor,
                limit: 25);

            // Verify exact request body bytes (store! = BorshSerialize, NO version byte on cursor or outpoint!)
            var expectedBody = new RawWriter();
            expectedBody.U16(1);
            expectedBody.U32(1);
            WriteAddress(expectedBody, MainnetAddr);
            expectedBody.U8(1); expectedBody.U64(100);
            expectedBody.U8(1); expectedBody.U64(2000);
            expectedBody.U8(1); // Some(cursor)
            expectedBody.U8(1); WriteAddress(expectedBody, MainnetAddr);
            expectedBody.U64(500);
            expectedBody.U8(1); expectedBody.Raw(HashA.ToBytes()); expectedBody.U32(2);
            expectedBody.U8(1); expectedBody.U64(25); // Option<usize> encoded as u64 in borsh 1.5.1
            Assert.Equal(expectedBody.ToArray(), ExtractReqBody(capturedFrame!));

            Assert.Single(page.Entries);
            Assert.Equal(MainnetAddr, page.Entries[0].Address);
            Assert.Equal(99999UL, page.Entries[0].Entry.Amount.Sompi);
            Assert.Equal(CovenantId1, page.Entries[0].Entry.CovenantId);
            Assert.NotNull(page.NextCursor);
            Assert.Equal(TestnetAddr, page.NextCursor!.StartAddress);
            Assert.Equal(701UL, page.NextCursor.StartDaaScore);
            Assert.Equal(HashB, page.NextCursor.StartOutpoint!.TransactionId);
            Assert.Equal(5u, page.NextCursor.StartOutpoint.Index);
        }

        [Fact]
        public async Task Borsh_getUtxosByCovenantIds_uses_op_155_and_exact_wire_layout()
        {
            var channel = new ScriptedBorshChannel();
            var client = new KaspaWrpcBorshClient(channel);
            byte[]? capturedFrame = null;

            channel.Handler = requestFrame =>
            {
                capturedFrame = requestFrame;
                var id = ReadReqId(requestFrame);
                var op = ReadReqOp(requestFrame);
                Assert.Equal((byte)155, op);

                var resp = new RawWriter();
                resp.U16(1);
                resp.Payload(list =>
                {
                    list.U32(1);
                    list.Payload(row => WriteUtxoRow(row, null, new OutPoint(HashA, 1), 42000, SampleScript, 888, false, CovenantId1));
                });
                resp.Payload(opt =>
                {
                    opt.U8(1);
                    opt.Payload(cur =>
                    {
                        cur.U8(1); // Serializer version
                        cur.Raw(CovenantId1.ToBytes());
                        cur.U64(889);
                        cur.U16(SampleScript.Version);
                        cur.VecBytes(SampleScript.Script);
                        cur.Payload(opInner =>
                        {
                            opInner.U8(1); // Outpoint Serializer version
                            opInner.Raw(HashB.ToBytes());
                            opInner.U32(9);
                        });
                    });
                });
                return OkFrame(id, op, resp.ToArray());
            };

            var reqCursor = new RpcUtxosByCovenantIdsCursor(CovenantId1, 800, SampleScript, new OutPoint(HashA, 0));
            var page = await client.GetUtxosByCovenantIdsAsync(
                new[] { CovenantId1 },
                scriptPublicKeys: new[] { SampleScript },
                fromDaaScore: null,
                toDaaScore: 9999,
                cursor: reqCursor,
                budget: 1000);

            var expectedBody = new RawWriter();
            expectedBody.U16(1);
            expectedBody.U32(1); expectedBody.Raw(CovenantId1.ToBytes());
            expectedBody.U32(1); expectedBody.U16(0); expectedBody.VecBytes(SampleScript.Script);
            expectedBody.U8(0); // from_daa_score = None
            expectedBody.U8(1); expectedBody.U64(9999);
            expectedBody.U8(1); // Some(cursor) via BorshSerialize (no version byte!)
            expectedBody.Raw(CovenantId1.ToBytes());
            expectedBody.U64(800);
            expectedBody.U16(0); expectedBody.VecBytes(SampleScript.Script);
            expectedBody.Raw(HashA.ToBytes());
            expectedBody.U32(0);
            expectedBody.U8(1); expectedBody.U64(1000);
            Assert.Equal(expectedBody.ToArray(), ExtractReqBody(capturedFrame!));

            Assert.Single(page.Entries);
            Assert.Equal(string.Empty, page.Entries[0].Address);
            Assert.Equal(CovenantId1, page.Entries[0].Entry.CovenantId);
            Assert.NotNull(page.NextCursor);
            Assert.Equal(CovenantId1, page.NextCursor!.StartCovenantId);
            Assert.Equal(889UL, page.NextCursor.StartDaaScore);
            Assert.Equal(9u, page.NextCursor.StartOutpoint.Index);
        }

        [Fact]
        public async Task Borsh_getTransactionsByAcceptingBlock_uses_op_156_for_hash_and_daa_score_and_decodes_v2_optional_tx()
        {
            var channel = new ScriptedBorshChannel();
            var client = new KaspaWrpcBorshClient(channel);
            var capturedBodies = new List<byte[]>();

            channel.Handler = requestFrame =>
            {
                var id = ReadReqId(requestFrame);
                var op = ReadReqOp(requestFrame);
                Assert.Equal((byte)156, op);
                capturedBodies.Add(ExtractReqBody(requestFrame));

                var resp = new RawWriter();
                resp.U16(1);
                resp.Payload(txList =>
                {
                    txList.U32(1);
                    txList.Payload(tx =>
                    {
                        tx.U16(1); // RpcOptionalTransaction struct_version
                        tx.U8(1); tx.U16(1); // version = Some(1)
                        tx.Payload(inList =>
                        {
                            inList.U32(1);
                            inList.Payload(inp =>
                            {
                                inp.U8(2); // v2 includes compute_budget
                                inp.Payload(opOpt =>
                                {
                                    opOpt.U8(1);
                                    opOpt.Payload(opInner =>
                                    {
                                        opInner.U8(1);
                                        opInner.U8(1); opInner.Raw(HashA.ToBytes());
                                        opInner.U8(1); opInner.U32(7);
                                    });
                                });
                                inp.U8(1); inp.VecBytes(new byte[] { 0xaa, 0xbb });
                                inp.U8(1); inp.U64(99);
                                inp.U8(1); inp.U8(2);
                                inp.Payload(vOpt =>
                                {
                                    vOpt.U8(1);
                                    vOpt.Payload(vInner =>
                                    {
                                        vInner.U8(1);
                                        vInner.Payload(uOpt =>
                                        {
                                            uOpt.U8(1);
                                            uOpt.Payload(u =>
                                            {
                                                u.U8(2); // v2 includes covenant_id
                                                u.U8(1); u.U64(5555);
                                                u.U8(1); u.U16(0); u.VecBytes(SampleScript.Script);
                                                u.U8(1); u.U64(123);
                                                u.U8(1); u.U8(0); // is_coinbase = false
                                                u.Payload(uvOpt =>
                                                {
                                                    uvOpt.U8(1);
                                                    uvOpt.Payload(uv =>
                                                    {
                                                        uv.U8(1);
                                                        uv.U8(1); uv.U8((byte)RpcScriptClass.PubKeyEcdsa);
                                                        uv.U8(1); WriteAddress(uv, MainnetAddr);
                                                    });
                                                });
                                                u.U8(1); u.Raw(CovenantId1.ToBytes());
                                            });
                                        });
                                    });
                                });
                                inp.U8(1); inp.U16(77); // compute_budget
                            });
                        });
                        tx.Payload(outList =>
                        {
                            outList.U32(1);
                            outList.Payload(outp =>
                            {
                                outp.U8(2); // v2 includes covenant
                                outp.U8(1); outp.U64(4444);
                                outp.U8(1); outp.U16(0); outp.VecBytes(SampleScript.Script);
                                outp.Payload(ovOpt => ovOpt.U8(0)); // verbose_data = None
                                outp.Payload(ncOpt =>
                                {
                                    ncOpt.U8(1);
                                    ncOpt.Payload(nc =>
                                    {
                                        nc.U8(1); // RpcNullableCovenantBinding version
                                        nc.Payload(cbOpt =>
                                        {
                                            cbOpt.U8(1);
                                            cbOpt.Payload(cb =>
                                            {
                                                cb.U8(1); // RpcCovenantBinding version
                                                cb.U16(0);
                                                cb.Raw(CovenantId1.ToBytes());
                                            });
                                        });
                                    });
                                });
                            });
                        });
                        tx.U8(1); tx.U64(10); // lock_time
                        tx.U8(1); tx.Raw(SubnetworkId.Native.ToBytes()); // subnetwork_id
                        tx.U8(1); tx.U64(0); // gas
                        tx.U8(1); tx.VecBytes(new byte[] { 0x01, 0x02 }); // payload
                        tx.U8(1); tx.U64(3210); // storage_mass
                        tx.Payload(tvOpt =>
                        {
                            tvOpt.U8(1);
                            tvOpt.Payload(tv =>
                            {
                                tv.U8(1);
                                tv.U8(1); tv.Raw(HashB.ToBytes());
                                tv.U8(1); tv.Raw(HashA.ToBytes());
                                tv.U8(1); tv.U64(1111);
                                tv.U8(0); // block_hash = None
                                tv.U8(0); // block_time = None
                            });
                        });
                    });
                });
                return OkFrame(id, op, resp.ToArray());
            };

            var txs1 = await client.GetTransactionsByAcceptingBlockAsync(RpcAcceptingBlock.FromHash(HashA), new[] { HashB });
            var txs2 = await client.GetTransactionsByAcceptingBlockAsync(RpcAcceptingBlock.FromDaaScore(123456UL), new[] { HashB });

            var expHash = new RawWriter();
            expHash.U16(1);
            expHash.Payload(ab => { ab.U8(1); ab.U8(0); ab.Raw(HashA.ToBytes()); });
            expHash.U32(1); expHash.Raw(HashB.ToBytes());
            Assert.Equal(expHash.ToArray(), capturedBodies[0]);

            var expDaa = new RawWriter();
            expDaa.U16(1);
            expDaa.Payload(ab => { ab.U8(1); ab.U8(1); ab.U64(123456UL); });
            expDaa.U32(1); expDaa.Raw(HashB.ToBytes());
            Assert.Equal(expDaa.ToArray(), capturedBodies[1]);

            var tx = Assert.Single(txs1);
            Assert.Single(txs2);
            Assert.Equal((ushort)1, tx.Version);
            Assert.Equal(10UL, tx.LockTime);
            Assert.Equal(SubnetworkId.Native, tx.SubnetworkId);
            Assert.Equal(new byte[] { 0x01, 0x02 }, tx.Payload);
            Assert.Equal(3210UL, tx.StorageMass);
            Assert.Equal(HashB, tx.VerboseData!.TransactionId);
            Assert.Equal(1111UL, tx.VerboseData.ComputeMass);
            Assert.Null(tx.VerboseData.BlockHash);

            var inp = Assert.Single(tx.Inputs);
            Assert.Equal((ushort)77, inp.ComputeBudget);
            Assert.Equal(5555UL, inp.VerboseData!.UtxoEntry!.Amount);
            Assert.Equal(CovenantId1, inp.VerboseData.UtxoEntry.CovenantId);
            Assert.Equal(RpcScriptClass.PubKeyEcdsa, inp.VerboseData.UtxoEntry.VerboseData!.ScriptPublicKeyType);
            Assert.Equal(MainnetAddr, inp.VerboseData.UtxoEntry.VerboseData.ScriptPublicKeyAddress);

            var outp = Assert.Single(tx.Outputs);
            Assert.Equal(4444UL, outp.Value);
            Assert.Equal(CovenantId1, outp.Covenant!.CovenantId);
        }

        [Fact]
        public async Task Validation_and_error_paths_throw_expected_exceptions()
        {
            var jsonClient = new KaspaWrpcJsonClient(new ScriptedJsonChannel());
            var borshClient = new KaspaWrpcBorshClient(new ScriptedBorshChannel());

            Assert.Throws<ArgumentNullException>(() => RpcAcceptingBlock.FromHash(null!));
            Assert.Throws<ArgumentNullException>(() => new RpcUtxosByAddressesV2Page(null!, null));
            Assert.Throws<ArgumentNullException>(() => new RpcUtxosByCovenantIdsPage(null!, null));
            Assert.Throws<ArgumentNullException>(() => new RpcUtxosByCovenantIdsCursor(null!, 0, SampleScript, new OutPoint(HashA, 0)));

            await Assert.ThrowsAsync<ArgumentNullException>(() => jsonClient.GetUtxosByAddressesV2Async(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => jsonClient.GetUtxosByCovenantIdsAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => jsonClient.GetTransactionsByAcceptingBlockAsync(null!, Array.Empty<uint256>()));
            await Assert.ThrowsAsync<ArgumentNullException>(() => jsonClient.GetTransactionsByAcceptingBlockAsync(RpcAcceptingBlock.FromDaaScore(0), null!));

            await Assert.ThrowsAsync<ArgumentNullException>(() => borshClient.GetUtxosByAddressesV2Async(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => borshClient.GetUtxosByCovenantIdsAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => borshClient.GetTransactionsByAcceptingBlockAsync(null!, Array.Empty<uint256>()));
            await Assert.ThrowsAsync<ArgumentNullException>(() => borshClient.GetTransactionsByAcceptingBlockAsync(RpcAcceptingBlock.FromDaaScore(0), null!));

            var badJsonChannel = new ScriptedJsonChannel
            {
                Handler = req =>
                {
                    using var doc = JsonDocument.Parse(req);
                    var id = doc.RootElement.GetProperty("id").GetInt64();
                    return "{\"id\":" + id + ",\"method\":\"getTransactionsByAcceptingBlock\",\"params\":{\"transactions\":[{\"inputs\":[],\"outputs\":[{\"verboseData\":{\"scriptPublicKeyType\":\"UnknownType\"}}]}]}}";
                },
            };
            var badJsonClient = new KaspaWrpcJsonClient(badJsonChannel);
            await Assert.ThrowsAsync<FormatException>(() => badJsonClient.GetTransactionsByAcceptingBlockAsync(RpcAcceptingBlock.FromDaaScore(1), Array.Empty<uint256>()));

            Assert.Throws<FormatException>(() => KaspaBorshCodec.ReadUtxosByAddressesV2(new byte[] { 1 }));
            Assert.Throws<FormatException>(() => KaspaBorshCodec.ReadUtxosByCovenantIds(new byte[] { 1 }));
            Assert.Throws<FormatException>(() => KaspaBorshCodec.ReadTransactionsByAcceptingBlock(new byte[] { 1 }));
        }

        private static ulong ReadReqId(byte[] frame)
        {
            Assert.Equal((byte)1, frame[0]);
            return BinaryPrimitives.ReadUInt64LittleEndian(frame.AsSpan(1, 8));
        }

        private static byte ReadReqOp(byte[] frame) => frame[9];

        private static byte[] ExtractReqBody(byte[] frame)
        {
            var len = BinaryPrimitives.ReadUInt32LittleEndian(frame.AsSpan(10, 4));
            var body = new byte[len];
            Buffer.BlockCopy(frame, 14, body, 0, (int)len);
            return body;
        }

        private static byte[] OkFrame(ulong id, byte op, byte[] body)
        {
            var w = new RawWriter();
            w.U8(1);
            w.U64(id);
            w.U8(KaspaBorshCodec.KindSuccess);
            w.U8(1);
            w.U8(op);
            w.U8(1); // Result::Ok in borsh 1.x
            w.VecBytes(body);
            return w.ToArray();
        }

        private static void WriteUtxoRow(RawWriter w, string? address, OutPoint outpoint, ulong amount, ScriptPubKey script, ulong daa, bool coinbase, uint256? covenantId)
        {
            w.U8(1);
            if (address == null)
            {
                w.U8(0);
            }
            else
            {
                w.U8(1);
                WriteAddress(w, address);
            }

            w.Payload(op =>
            {
                op.U8(1);
                op.Raw(outpoint.TransactionId.ToBytes());
                op.U32(outpoint.Index);
            });
            w.Payload(entry =>
            {
                entry.U8(2);
                entry.U64(amount);
                entry.U16(script.Version);
                entry.VecBytes(script.Script);
                entry.U64(daa);
                entry.U8(coinbase ? (byte)1 : (byte)0);
                if (covenantId == null)
                {
                    entry.U8(0);
                }
                else
                {
                    entry.U8(1);
                    entry.Raw(covenantId.ToBytes());
                }
            });
        }

        private static void WriteAddress(RawWriter w, string address)
        {
            var parsed = KaspaAddress.Parse(address);
            byte prefix = parsed.Network.AddressPrefix == Network.Mainnet.AddressPrefix ? (byte)0 : (byte)1;
            w.U8(prefix);
            w.U8((byte)parsed.Version);
            w.VecBytes(parsed.Payload);
        }

        private sealed class ScriptedJsonChannel : IKaspaJsonChannel
        {
            public Func<string, string>? Handler { get; set; }

            public Task<string> ExchangeAsync(string request, CancellationToken cancellationToken = default)
            {
                if (Handler == null)
                {
                    throw new InvalidOperationException("No handler configured.");
                }

                return Task.FromResult(Handler(request));
            }
        }

        private sealed class ScriptedBorshChannel : IKaspaBorshChannel
        {
            public Func<byte[], byte[]>? Handler { get; set; }

            public event Action<byte[]>? NotificationReceived
            {
                add { }
                remove { }
            }

            public Task<byte[]> ExchangeAsync(byte[] request, CancellationToken cancellationToken = default)
            {
                if (Handler == null)
                {
                    throw new InvalidOperationException("No handler configured.");
                }

                return Task.FromResult(Handler(request));
            }
        }

        private sealed class RawWriter
        {
            private readonly MemoryStream _stream = new MemoryStream();

            public void U8(byte v) => _stream.WriteByte(v);

            public void U16(ushort v)
            {
                var b = new byte[2];
                BinaryPrimitives.WriteUInt16LittleEndian(b, v);
                Raw(b);
            }

            public void U32(uint v)
            {
                var b = new byte[4];
                BinaryPrimitives.WriteUInt32LittleEndian(b, v);
                Raw(b);
            }

            public void U64(ulong v)
            {
                var b = new byte[8];
                BinaryPrimitives.WriteUInt64LittleEndian(b, v);
                Raw(b);
            }

            public void Raw(byte[] bytes) => _stream.Write(bytes, 0, bytes.Length);

            public void VecBytes(byte[] bytes)
            {
                U32((uint)bytes.Length);
                Raw(bytes);
            }

            public void Payload(Action<RawWriter> write)
            {
                var inner = new RawWriter();
                write(inner);
                VecBytes(inner.ToArray());
            }

            public byte[] ToArray() => _stream.ToArray();
        }
    }
}
