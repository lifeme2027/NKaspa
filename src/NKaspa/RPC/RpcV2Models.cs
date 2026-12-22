namespace NKaspa.RPC
{
    /// <summary>
    /// Continuation cursor for <see cref="IKaspaRpcClient.GetUtxosByAddressesV2Async"/>.
    /// Matches rusty-kaspa <c>RpcGetUtxosByAddressesCursor</c> (<c>v2.3.0</c>).
    /// </summary>
    public sealed class RpcUtxosByAddressesCursor
    {
        /// <summary>Creates a pagination cursor for <c>getUtxosByAddressesV2</c>.</summary>
        public RpcUtxosByAddressesCursor(string? startAddress, ulong startDaaScore, OutPoint? startOutpoint)
        {
            StartAddress = startAddress;
            StartDaaScore = startDaaScore;
            StartOutpoint = startOutpoint;
        }

        /// <summary>Cursor start address, or null when omitted.</summary>
        public string? StartAddress { get; }

        /// <summary>Cursor start DAA score.</summary>
        public ulong StartDaaScore { get; }

        /// <summary>Cursor start outpoint, or null when omitted.</summary>
        public OutPoint? StartOutpoint { get; }
    }

    /// <summary>
    /// One page returned by <see cref="IKaspaRpcClient.GetUtxosByAddressesV2Async"/>.
    /// Matches rusty-kaspa <c>GetUtxosByAddressesV2Response</c> (<c>v2.3.0</c>).
    /// </summary>
    public sealed class RpcUtxosByAddressesV2Page
    {
        /// <summary>Creates a UTXO page.</summary>
        /// <exception cref="System.ArgumentNullException"><paramref name="entries"/> is null.</exception>
        public RpcUtxosByAddressesV2Page(IReadOnlyList<RpcUtxo> entries, RpcUtxosByAddressesCursor? nextCursor)
        {
            Entries = entries ?? throw new ArgumentNullException(nameof(entries));
            NextCursor = nextCursor;
        }

        /// <summary>UTXO entries in this page.</summary>
        public IReadOnlyList<RpcUtxo> Entries { get; }

        /// <summary>Cursor for the next page, or null when there are no more pages.</summary>
        public RpcUtxosByAddressesCursor? NextCursor { get; }
    }

    /// <summary>
    /// Continuation cursor for <see cref="IKaspaRpcClient.GetUtxosByCovenantIdsAsync"/>.
    /// Matches rusty-kaspa <c>RpcGetUtxosByCovenantIdsCursor</c> (<c>v2.3.0</c>).
    /// </summary>
    public sealed class RpcUtxosByCovenantIdsCursor
    {
        /// <summary>Creates a pagination cursor for <c>getUtxosByCovenantIds</c>.</summary>
        /// <exception cref="System.ArgumentNullException">
        /// <paramref name="startCovenantId"/>, <paramref name="startScriptPublicKey"/>, or <paramref name="startOutpoint"/> is null.
        /// </exception>
        public RpcUtxosByCovenantIdsCursor(
            uint256 startCovenantId,
            ulong startDaaScore,
            ScriptPubKey startScriptPublicKey,
            OutPoint startOutpoint)
        {
            StartCovenantId = startCovenantId ?? throw new ArgumentNullException(nameof(startCovenantId));
            StartDaaScore = startDaaScore;
            StartScriptPublicKey = startScriptPublicKey ?? throw new ArgumentNullException(nameof(startScriptPublicKey));
            StartOutpoint = startOutpoint ?? throw new ArgumentNullException(nameof(startOutpoint));
        }

        /// <summary>Cursor start covenant id.</summary>
        public uint256 StartCovenantId { get; }

        /// <summary>Cursor start DAA score.</summary>
        public ulong StartDaaScore { get; }

        /// <summary>Cursor start locking script.</summary>
        public ScriptPubKey StartScriptPublicKey { get; }

        /// <summary>Cursor start outpoint.</summary>
        public OutPoint StartOutpoint { get; }
    }

    /// <summary>
    /// One page returned by <see cref="IKaspaRpcClient.GetUtxosByCovenantIdsAsync"/>.
    /// Matches rusty-kaspa <c>GetUtxosByCovenantIdsResponse</c> (<c>v2.3.0</c>).
    /// </summary>
    public sealed class RpcUtxosByCovenantIdsPage
    {
        /// <summary>Creates a covenant UTXO page.</summary>
        /// <exception cref="System.ArgumentNullException"><paramref name="entries"/> is null.</exception>
        public RpcUtxosByCovenantIdsPage(IReadOnlyList<RpcUtxo> entries, RpcUtxosByCovenantIdsCursor? nextCursor)
        {
            Entries = entries ?? throw new ArgumentNullException(nameof(entries));
            NextCursor = nextCursor;
        }

        /// <summary>UTXO entries in this page, in ascending covenant id order. <see cref="RpcUtxo.Address"/> is empty when the node omits an address for a non-standard script.</summary>
        public IReadOnlyList<RpcUtxo> Entries { get; }

        /// <summary>Cursor for the next page, or null when there are no more pages.</summary>
        public RpcUtxosByCovenantIdsCursor? NextCursor { get; }
    }

    /// <summary>
    /// Identifies an accepting block by either its block hash or its exact selected-chain DAA score.
    /// Matches rusty-kaspa <c>RpcAcceptingBlock</c> (<c>v2.3.0</c>).
    /// </summary>
    public sealed class RpcAcceptingBlock
    {
        private RpcAcceptingBlock(uint256? hash, ulong? daaScore)
        {
            Hash = hash;
            DaaScore = daaScore;
        }

        /// <summary>Creates a selector targeting a specific accepting block hash.</summary>
        /// <exception cref="System.ArgumentNullException"><paramref name="hash"/> is null.</exception>
        public static RpcAcceptingBlock FromHash(uint256 hash)
        {
            if (hash == null)
            {
                throw new ArgumentNullException(nameof(hash));
            }

            return new RpcAcceptingBlock(hash, null);
        }

        /// <summary>Creates a selector targeting an accepting block by its exact selected-chain DAA score.</summary>
        public static RpcAcceptingBlock FromDaaScore(ulong daaScore)
        {
            return new RpcAcceptingBlock(null, daaScore);
        }

        /// <summary>Accepting block hash when selected by hash; otherwise null.</summary>
        public uint256? Hash { get; }

        /// <summary>Accepting block DAA score when selected by DAA score; otherwise null.</summary>
        public ulong? DaaScore { get; }
    }

    /// <summary>
    /// Standard Kaspa script class returned in RPC verbose data.
    /// Matches rusty-kaspa <c>kaspa_txscript::script_class::ScriptClass</c> (<c>#[repr(u8)]</c>).
    /// </summary>
    public enum RpcScriptClass : byte
    {
        /// <summary>Unrecognized or non-standard script.</summary>
        NonStandard = 0,

        /// <summary>Pay to Schnorr public key.</summary>
        PubKey = 1,

        /// <summary>Pay to ECDSA public key.</summary>
        PubKeyEcdsa = 2,

        /// <summary>Pay to script hash (P2SH).</summary>
        ScriptHash = 3,
    }

    /// <summary>Verbose data on an <see cref="RpcOptionalUtxoEntry"/>.</summary>
    public sealed class RpcOptionalUtxoEntryVerboseData
    {
        /// <summary>Creates UTXO entry verbose data.</summary>
        public RpcOptionalUtxoEntryVerboseData(RpcScriptClass? scriptPublicKeyType, string? scriptPublicKeyAddress)
        {
            ScriptPublicKeyType = scriptPublicKeyType;
            ScriptPublicKeyAddress = scriptPublicKeyAddress;
        }

        /// <summary>Classified script type, when supplied.</summary>
        public RpcScriptClass? ScriptPublicKeyType { get; }

        /// <summary>Address derived from the script public key, when supplied.</summary>
        public string? ScriptPublicKeyAddress { get; }
    }

    /// <summary>Optional UTXO entry fields returned inside <see cref="RpcOptionalTransactionInputVerboseData"/>.</summary>
    public sealed class RpcOptionalUtxoEntry
    {
        /// <summary>Creates an optional UTXO entry.</summary>
        public RpcOptionalUtxoEntry(
            ulong? amount,
            ScriptPubKey? scriptPublicKey,
            ulong? blockDaaScore,
            bool? isCoinbase,
            RpcOptionalUtxoEntryVerboseData? verboseData,
            uint256? covenantId = null)
        {
            Amount = amount;
            ScriptPublicKey = scriptPublicKey;
            BlockDaaScore = blockDaaScore;
            IsCoinbase = isCoinbase;
            VerboseData = verboseData;
            CovenantId = covenantId;
        }

        /// <summary>Output amount in sompi, when supplied.</summary>
        public ulong? Amount { get; }

        /// <summary>Locking script, when supplied.</summary>
        public ScriptPubKey? ScriptPublicKey { get; }

        /// <summary>Block DAA score, when supplied.</summary>
        public ulong? BlockDaaScore { get; }

        /// <summary>Whether the output is coinbase, when supplied.</summary>
        public bool? IsCoinbase { get; }

        /// <summary>Verbose data, when supplied.</summary>
        public RpcOptionalUtxoEntryVerboseData? VerboseData { get; }

        /// <summary>Covenant id, when supplied.</summary>
        public uint256? CovenantId { get; }
    }

    /// <summary>Optional transaction outpoint fields returned inside <see cref="RpcOptionalTransactionInput"/>.</summary>
    public sealed class RpcOptionalTransactionOutpoint
    {
        /// <summary>Creates an optional outpoint.</summary>
        public RpcOptionalTransactionOutpoint(uint256? transactionId, uint? index)
        {
            TransactionId = transactionId;
            Index = index;
        }

        /// <summary>Referenced transaction id, when supplied.</summary>
        public uint256? TransactionId { get; }

        /// <summary>Referenced output index, when supplied.</summary>
        public uint? Index { get; }
    }

    /// <summary>Verbose data on an <see cref="RpcOptionalTransactionInput"/>.</summary>
    public sealed class RpcOptionalTransactionInputVerboseData
    {
        /// <summary>Creates input verbose data.</summary>
        public RpcOptionalTransactionInputVerboseData(RpcOptionalUtxoEntry? utxoEntry)
        {
            UtxoEntry = utxoEntry;
        }

        /// <summary>Spent UTXO entry populated by the node, when supplied.</summary>
        public RpcOptionalUtxoEntry? UtxoEntry { get; }
    }

    /// <summary>Optional transaction input returned inside <see cref="RpcOptionalTransaction"/>.</summary>
    public sealed class RpcOptionalTransactionInput
    {
        private readonly byte[]? _signatureScript;

        /// <summary>Creates an optional transaction input.</summary>
        public RpcOptionalTransactionInput(
            RpcOptionalTransactionOutpoint? previousOutpoint,
            byte[]? signatureScript,
            ulong? sequence,
            byte? sigOpCount,
            ushort? computeBudget,
            RpcOptionalTransactionInputVerboseData? verboseData)
        {
            PreviousOutpoint = previousOutpoint;
            _signatureScript = signatureScript == null ? null : (byte[])signatureScript.Clone();
            Sequence = sequence;
            SigOpCount = sigOpCount;
            ComputeBudget = computeBudget;
            VerboseData = verboseData;
        }

        /// <summary>Previous outpoint, when supplied.</summary>
        public RpcOptionalTransactionOutpoint? PreviousOutpoint { get; }

        /// <summary>Copy of the signature script bytes, or null when omitted.</summary>
        public byte[]? SignatureScript => _signatureScript == null ? null : (byte[])_signatureScript.Clone();

        /// <summary>Input sequence number, when supplied.</summary>
        public ulong? Sequence { get; }

        /// <summary>Sig-op count, when supplied.</summary>
        public byte? SigOpCount { get; }

        /// <summary>Compute budget, when supplied (Borsh struct v2+).</summary>
        public ushort? ComputeBudget { get; }

        /// <summary>Verbose data carrying the spent UTXO entry, when supplied.</summary>
        public RpcOptionalTransactionInputVerboseData? VerboseData { get; }
    }

    /// <summary>Verbose data on an <see cref="RpcOptionalTransactionOutput"/>.</summary>
    public sealed class RpcOptionalTransactionOutputVerboseData
    {
        /// <summary>Creates output verbose data.</summary>
        public RpcOptionalTransactionOutputVerboseData(RpcScriptClass? scriptPublicKeyType, string? scriptPublicKeyAddress)
        {
            ScriptPublicKeyType = scriptPublicKeyType;
            ScriptPublicKeyAddress = scriptPublicKeyAddress;
        }

        /// <summary>Classified script type, when supplied.</summary>
        public RpcScriptClass? ScriptPublicKeyType { get; }

        /// <summary>Address derived from the script public key, when supplied.</summary>
        public string? ScriptPublicKeyAddress { get; }
    }

    /// <summary>Optional transaction output returned inside <see cref="RpcOptionalTransaction"/>.</summary>
    public sealed class RpcOptionalTransactionOutput
    {
        /// <summary>Creates an optional transaction output.</summary>
        public RpcOptionalTransactionOutput(
            ulong? value,
            ScriptPubKey? scriptPublicKey,
            RpcOptionalTransactionOutputVerboseData? verboseData,
            CovenantBinding? covenant = null)
        {
            Value = value;
            ScriptPublicKey = scriptPublicKey;
            VerboseData = verboseData;
            Covenant = covenant;
        }

        /// <summary>Output amount in sompi, when supplied.</summary>
        public ulong? Value { get; }

        /// <summary>Locking script, when supplied.</summary>
        public ScriptPubKey? ScriptPublicKey { get; }

        /// <summary>Verbose data, when supplied.</summary>
        public RpcOptionalTransactionOutputVerboseData? VerboseData { get; }

        /// <summary>Covenant binding, when supplied (Borsh struct v2+).</summary>
        public CovenantBinding? Covenant { get; }
    }

    /// <summary>Verbose data on an <see cref="RpcOptionalTransaction"/>.</summary>
    public sealed class RpcOptionalTransactionVerboseData
    {
        /// <summary>Creates transaction verbose data.</summary>
        public RpcOptionalTransactionVerboseData(
            uint256? transactionId,
            uint256? hash,
            ulong? computeMass,
            uint256? blockHash,
            ulong? blockTime)
        {
            TransactionId = transactionId;
            Hash = hash;
            ComputeMass = computeMass;
            BlockHash = blockHash;
            BlockTime = blockTime;
        }

        /// <summary>Transaction id, when supplied.</summary>
        public uint256? TransactionId { get; }

        /// <summary>Transaction hash, when supplied.</summary>
        public uint256? Hash { get; }

        /// <summary>Compute mass, when supplied.</summary>
        public ulong? ComputeMass { get; }

        /// <summary>Containing block hash, when supplied.</summary>
        public uint256? BlockHash { get; }

        /// <summary>Containing block time in milliseconds, when supplied.</summary>
        public ulong? BlockTime { get; }
    }

    /// <summary>
    /// Transaction with optional fields returned by <see cref="IKaspaRpcClient.GetTransactionsByAcceptingBlockAsync"/>.
    /// Matches rusty-kaspa <c>RpcOptionalTransaction</c> (<c>v2.3.0</c>).
    /// </summary>
    public sealed class RpcOptionalTransaction
    {
        private readonly byte[]? _payload;

        /// <summary>Creates an optional transaction.</summary>
        /// <exception cref="System.ArgumentNullException"><paramref name="inputs"/> or <paramref name="outputs"/> is null.</exception>
        public RpcOptionalTransaction(
            ushort? version,
            IReadOnlyList<RpcOptionalTransactionInput> inputs,
            IReadOnlyList<RpcOptionalTransactionOutput> outputs,
            ulong? lockTime,
            SubnetworkId? subnetworkId,
            ulong? gas,
            byte[]? payload,
            ulong? storageMass,
            RpcOptionalTransactionVerboseData? verboseData)
        {
            Version = version;
            Inputs = inputs ?? throw new ArgumentNullException(nameof(inputs));
            Outputs = outputs ?? throw new ArgumentNullException(nameof(outputs));
            LockTime = lockTime;
            SubnetworkId = subnetworkId;
            Gas = gas;
            _payload = payload == null ? null : (byte[])payload.Clone();
            StorageMass = storageMass;
            VerboseData = verboseData;
        }

        /// <summary>Transaction version, when supplied.</summary>
        public ushort? Version { get; }

        /// <summary>Transaction inputs.</summary>
        public IReadOnlyList<RpcOptionalTransactionInput> Inputs { get; }

        /// <summary>Transaction outputs.</summary>
        public IReadOnlyList<RpcOptionalTransactionOutput> Outputs { get; }

        /// <summary>Transaction lock time, when supplied.</summary>
        public ulong? LockTime { get; }

        /// <summary>Subnetwork id, when supplied.</summary>
        public SubnetworkId? SubnetworkId { get; }

        /// <summary>Gas, when supplied.</summary>
        public ulong? Gas { get; }

        /// <summary>Copy of the payload bytes, or null when omitted.</summary>
        public byte[]? Payload => _payload == null ? null : (byte[])_payload.Clone();

        /// <summary>Storage mass, when supplied.</summary>
        public ulong? StorageMass { get; }

        /// <summary>Verbose data, when supplied.</summary>
        public RpcOptionalTransactionVerboseData? VerboseData { get; }
    }
}
