namespace obxodka.Shared.Stealth.ClientHello;

//генерация структуры tls 1.3 clienthello для chromium 155+ (x25519mlkem768, ml-dsa, alps 0x44cd, trust_anchors 0xca34, grease ech 0xfe0d)
public static class ChromiumHello
{
    //полный набор из 15 шифрокомплектов chrome 155 (без ведущего grease)
    internal static readonly ushort[] Chrome155Ciphers =
    [
        0x1301, // TLS_AES_128_GCM_SHA256
        0x1302, // TLS_AES_256_GCM_SHA384
        0x1303, // TLS_CHACHA20_POLY1305_SHA256
        0xc02b, // ECDHE-ECDSA-AES128-GCM-SHA256
        0xc02f, // ECDHE-RSA-AES128-GCM-SHA256
        0xc02c, // ECDHE-ECDSA-AES256-GCM-SHA384
        0xc030, // ECDHE-RSA-AES256-GCM-SHA384
        0xcca9, // ECDHE-ECDSA-CHACHA20-POLY1305
        0xcca8, // ECDHE-RSA-CHACHA20-POLY1305
        0xc013, // ECDHE-RSA-AES128-CBC-SHA
        0xc014, // ECDHE-RSA-AES256-CBC-SHA
        0x009c, // RSA-AES128-GCM-SHA256
        0x009d, // RSA-AES256-GCM-SHA384
        0x002f, // RSA-AES128-CBC-SHA
        0x0035  // RSA-AES256-CBC-SHA
    ];

    //алгоритмы подписи chrome 155 с поддержкой постквантовых ml-dsa (перед ними пишется grease)
    internal static readonly ushort[] Chrome155SignatureAlgorithms =
    [
        0x0904, // mldsa44
        0x0905, // mldsa65
        0x0906, // mldsa87
        0x0403, // ecdsa_secp256r1_sha256
        0x0804, // rsa_pss_rsae_sha256
        0x0401, // rsa_pkcs1_sha256
        0x0503, // ecdsa_secp384r1_sha384
        0x0805, // rsa_pss_rsae_sha384
        0x0501, // rsa_pkcs1_sha384
        0x0806, // rsa_pss_rsae_sha512
        0x0601  // rsa_pkcs1_sha512
    ];

    //готовое тело расширения trust_anchors (0xca34): 28 идентификаторов chrome 155 root store в лексикографическом порядке
    internal static readonly byte[] Chrome155TrustAnchorsBody = BuildChrome155TrustAnchorsBody();

    //длины полезной нагрузки grease ech из семейства chrome 155 (укладываются в 2048b буферы)
    private static readonly int[] s_greaseEchPayloadLengths = [144, 176];

    private static byte[] BuildChrome155TrustAnchorsBody()
    {
        byte[][] ids =
        [
            [0x82, 0xdf, 0x13, 0x02, 0x01],
            [0x82, 0xdf, 0x13, 0x02, 0x06],
            [0x82, 0xdf, 0x13, 0x02, 0x0d],
            [0x82, 0xdf, 0x13, 0x02, 0x0e],
            [0x82, 0xdf, 0x13, 0x02, 0x0f],
            [0x82, 0xdf, 0x13, 0x02, 0x12],
            [0x82, 0xdf, 0x13, 0x02, 0x13],
            [0x82, 0xdf, 0x13, 0x02, 0x14],
            [0x83, 0x9a, 0x64, 0x8c, 0x9b, 0x2d, 0x01, 0x07],
            [0x83, 0x9a, 0x64, 0x8c, 0x9b, 0x2d, 0x01, 0x08],
            [0x83, 0x9a, 0x64, 0x8c, 0x9b, 0x2d, 0x01, 0x09],
            [0x83, 0x9a, 0x64, 0x8c, 0x9b, 0x2d, 0x01, 0x0a],
            [0x83, 0x9a, 0x64, 0x8c, 0x9b, 0x2d, 0x01, 0x0b],
            [0x83, 0x9a, 0x64, 0x8c, 0x9b, 0x2d, 0x01, 0x0c],
            [0x83, 0x9a, 0x64, 0x8c, 0x9b, 0x2d, 0x01, 0x0d],
            [0x83, 0x9a, 0x64, 0x8c, 0x9b, 0x2d, 0x01, 0x12],
            [0x83, 0x9a, 0x64, 0x8c, 0x9b, 0x2d, 0x01, 0x13],
            [0xd6, 0x79, 0x09, 0x01],
            [0xd6, 0x79, 0x09, 0x04],
            [0xd6, 0x79, 0x09, 0x05],
            [0xd6, 0x79, 0x09, 0x06],
            [0xd6, 0x79, 0x09, 0x07],
            [0xd6, 0x79, 0x09, 0x08],
            [0xd6, 0x79, 0x09, 0x0a],
            [0xd6, 0x79, 0x09, 0x0b],
            [0xd6, 0x79, 0x09, 0x0c],
            [0xd6, 0x79, 0x09, 0x0d],
            [0xd6, 0x79, 0x09, 0x0f]
        ];

        var listLen = 0;
        foreach (var id in ids)
        {
            listLen += 1 + id.Length;
        }

        var body = new byte[2 + listLen];
        BinaryPrimitives.WriteUInt16BigEndian(body.AsSpan(0, 2), (ushort)listLen);
        var pos = 2;
        foreach (var id in ids)
        {
            body[pos++] = (byte)id.Length;
            id.CopyTo(body.AsSpan(pos));
            pos += id.Length;
        }

        return body;
    }

    //перемешивание порядка внутренних расширений tls аналогично boringssl chrome 106-155
    internal static void ShuffleOrder(Span<byte> order)
    {
        for (var i = order.Length - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }
    }

    //запись расширения grease encrypted_client_hello (0xfe0d) по спецификации chrome 155
    internal static void WriteGreaseEchExtension(byte[] buffer, ref int offset)
    {
        var payloadLen = s_greaseEchPayloadLengths[RandomNumberGenerator.GetInt32(s_greaseEchPayloadLengths.Length)];
        //outer(1) + kdf(2) + aead(2) + config_id(1) + enc_len(2) + enc(32) + payload_len(2) + payload
        var bodyLen = 1 + 2 + 2 + 1 + 2 + 32 + 2 + payloadLen;

        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), 0xfe0d);
        offset += 2;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), (ushort)bodyLen);
        offset += 2;

        buffer[offset++] = 0x00; // client_hello_type = outer
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), 0x0001); // HKDF-SHA256
        offset += 2;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), 0x0001); // AES-128-GCM
        offset += 2;
        buffer[offset++] = (byte)RandomNumberGenerator.GetInt32(256); // случайный config_id

        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), 32);
        offset += 2;
        RandomNumberGenerator.Fill(buffer.AsSpan(offset, 32));
        offset += 32;

        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), (ushort)payloadLen);
        offset += 2;
        RandomNumberGenerator.Fill(buffer.AsSpan(offset, payloadLen));
        offset += payloadLen;
    }

    public static byte[] Build(
        ReadOnlySpan<byte> sni,
        ReadOnlySpan<byte> sessionId = default,
        bool isPostQuantum = true)
    {
        var buffer = GC.AllocateUninitializedArray<byte>(isPostQuantum ? 3072 : 1024);
        var offset = 0;

        //заголовок handshake clienthello
        buffer[offset++] = 0x01;

        var handshakeLengthPos = offset;
        offset += 3;

        //версия legacy tls 1.2
        buffer[offset++] = 0x03;
        buffer[offset++] = 0x03;

        //случайные 32 байта клиента
        RandomNumberGenerator.Fill(buffer.AsSpan(offset, 32));
        offset += 32;

        //идентификатор сессии session id
        if (sessionId.Length > 0)
        {
            buffer[offset++] = (byte)sessionId.Length;
            sessionId.CopyTo(buffer.AsSpan(offset));
            offset += sessionId.Length;
        }
        else
        {
            buffer[offset++] = 32;
            RandomNumberGenerator.Fill(buffer.AsSpan(offset, 32));
            offset += 32;
        }

        //шифрокомплекты grease и chrome 155
        var greaseCipher = TlsGreaseHelper.GetRandomGrease();
        var cipherListByteLen = (1 + Chrome155Ciphers.Length) * 2;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), (ushort)cipherListByteLen);
        offset += 2;

        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), greaseCipher);
        offset += 2;

        foreach (var cipher in Chrome155Ciphers)
        {
            BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), cipher);
            offset += 2;
        }

        //сжатие null
        buffer[offset++] = 0x01;
        buffer[offset++] = 0x00;

        //расширения tls
        var extLengthPos = offset;
        offset += 2;

        WriteExtensions(buffer, ref offset, sni, isPostQuantum);

        var extLength = offset - extLengthPos - 2;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(extLengthPos, 2), (ushort)extLength);

        //длина handshake
        var handshakeLength = offset - handshakeLengthPos - 3;
        buffer[handshakeLengthPos] = (byte)(handshakeLength >> 16);
        buffer[handshakeLengthPos + 1] = (byte)(handshakeLength >> 8);
        buffer[handshakeLengthPos + 2] = (byte)handshakeLength;

        //обертка в tls record layer
        var record = GC.AllocateUninitializedArray<byte>(offset + 5);
        record[0] = 0x16;
        record[1] = 0x03;
        record[2] = 0x01;
        BinaryPrimitives.WriteUInt16BigEndian(record.AsSpan(3, 2), (ushort)offset);
        buffer.AsSpan(0, offset).CopyTo(record.AsSpan(5));

        return record;
    }

    private static void WriteExtensions(byte[] buffer, ref int offset, ReadOnlySpan<byte> sni, bool isPostQuantum)
    {
        var greaseExt1 = TlsGreaseHelper.GetRandomGrease();
        var greaseExt2 = TlsGreaseHelper.GetRandomGrease();
        while (greaseExt2 == greaseExt1)
        {
            greaseExt2 = TlsGreaseHelper.GetRandomGrease();
        }

        var greaseGroup = TlsGreaseHelper.GetRandomGrease();

        WriteExtension(buffer, ref offset, greaseExt1, []); //ведущий grease

        //перемешиваемый набор внутренних расширений chrome 155
        Span<byte> innerOrder = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16];
        ShuffleOrder(innerOrder);

        foreach (var extId in innerOrder)
        {
            switch (extId)
            {
                case 0:
                    if (sni.Length > 0)
                    {
                        WriteServerName(buffer, ref offset, sni); //sni
                    }

                    break;
                case 1:
                    WriteExtension(buffer, ref offset, 0x0017, []); //extended master secret
                    break;
                case 2:
                    WriteExtension(buffer, ref offset, 0xff01, [0x00]); //renegotiation info
                    break;
                case 3:
                    WriteSupportedGroups(buffer, ref offset, greaseGroup, isPostQuantum); //supported groups
                    break;
                case 4:
                    WriteExtension(buffer, ref offset, 0x000b, [0x01, 0x00]); //ec point formats
                    break;
                case 5:
                    WriteExtension(buffer, ref offset, 0x0023, []); //session ticket
                    break;
                case 6:
                    WriteAlpn(buffer, ref offset); //alpn
                    break;
                case 7:
                    WriteExtension(buffer, ref offset, 0x0005, [0x01, 0x00, 0x00, 0x00, 0x00]); //status request
                    break;
                case 8:
                    WriteSignatureAlgorithms(buffer, ref offset); //signature algorithms (grease + ml-dsa)
                    break;
                case 9:
                    WriteExtension(buffer, ref offset, 0x0012, []); //signed certificate timestamp
                    break;
                case 10:
                    WriteKeyShare(buffer, ref offset, greaseGroup, isPostQuantum); //key share
                    break;
                case 11:
                    WriteExtension(buffer, ref offset, 0x002d, [0x01, 0x01]); //psk modes
                    break;
                case 12:
                    WriteSupportedVersions(buffer, ref offset); //supported versions
                    break;
                case 13:
                    WriteExtension(buffer, ref offset, 0x001b, [0x02, 0x00, 0x02]); //brotli cert
                    break;
                case 14:
                    WriteExtension(buffer, ref offset, 0x44cd, [0x00, 0x03, 0x02, 0x68, 0x32]); //application settings new (alps h2)
                    break;
                case 15:
                    if (isPostQuantum)
                    {
                        WriteExtension(buffer, ref offset, 0xca34, Chrome155TrustAnchorsBody); //trust anchors
                    }

                    break;
                case 16:
                    if (isPostQuantum)
                    {
                        WriteGreaseEchExtension(buffer, ref offset); //grease ech
                    }

                    break;
            }
        }

        WriteExtension(buffer, ref offset, greaseExt2, [0x00]); //завершающий grease

        //для не-pq профиля добираем классический паддинг 512b; для chrome 155 pq паддинг 0x0015 не используется
        if (!isPostQuantum)
        {
            const int targetSize = 512;
            var currentRecordSize = offset + 5 + 4;
            if (currentRecordSize < targetSize)
            {
                WritePadding(buffer, ref offset, targetSize - currentRecordSize);
            }
        }
    }

    private static void WriteExtension(byte[] buffer, ref int offset, ushort type, ReadOnlySpan<byte> data)
    {
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), type);
        offset += 2;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), (ushort)data.Length);
        offset += 2;
        if (data.Length > 0)
        {
            data.CopyTo(buffer.AsSpan(offset));
            offset += data.Length;
        }
    }

    private static void WriteServerName(byte[] buffer, ref int offset, ReadOnlySpan<byte> sni)
    {
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), 0x0000);
        offset += 2;

        var extLengthPos = offset;
        offset += 2;

        var listLengthPos = offset;
        offset += 2;

        buffer[offset++] = 0x00;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), (ushort)sni.Length);
        offset += 2;
        sni.CopyTo(buffer.AsSpan(offset));
        offset += sni.Length;

        var listLength = offset - listLengthPos - 2;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(listLengthPos, 2), (ushort)listLength);

        var extLength = offset - extLengthPos - 2;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(extLengthPos, 2), (ushort)extLength);
    }

    private static void WriteSupportedGroups(byte[] buffer, ref int offset, ushort greaseGroup, bool isPostQuantum)
    {
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), 0x000a);
        offset += 2;

        var extLengthPos = offset;
        offset += 2;

        var listLengthPos = offset;
        offset += 2;

        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), greaseGroup);
        offset += 2;

        if (isPostQuantum)
        {
            //постквантовый гибридный обмен ключами x25519mlkem768
            BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), 0x11ec);
            offset += 2;
        }

        ReadOnlySpan<ushort> groups = [0x001d, 0x0017, 0x0018];
        foreach (var group in groups)
        {
            BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), group);
            offset += 2;
        }

        var listLength = offset - listLengthPos - 2;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(listLengthPos, 2), (ushort)listLength);

        var extLength = offset - extLengthPos - 2;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(extLengthPos, 2), (ushort)extLength);
    }

    private static void WriteAlpn(byte[] buffer, ref int offset)
    {
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), 0x0010);
        offset += 2;

        ReadOnlySpan<byte> alpnPayload = [0x00, 0x0c, 0x02, 0x68, 0x32, 0x08, 0x68, 0x74, 0x74, 0x70, 0x2f, 0x31, 0x2e, 0x31];
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), (ushort)alpnPayload.Length);
        offset += 2;
        alpnPayload.CopyTo(buffer.AsSpan(offset));
        offset += alpnPayload.Length;
    }

    private static void WriteSignatureAlgorithms(byte[] buffer, ref int offset)
    {
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), 0x000d);
        offset += 2;

        var greaseSig = TlsGreaseHelper.GetRandomGrease();
        var byteLen = (1 + Chrome155SignatureAlgorithms.Length) * 2;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), (ushort)(byteLen + 2));
        offset += 2;

        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), (ushort)byteLen);
        offset += 2;

        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), greaseSig);
        offset += 2;

        foreach (var algo in Chrome155SignatureAlgorithms)
        {
            BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), algo);
            offset += 2;
        }
    }

    private static void WriteKeyShare(byte[] buffer, ref int offset, ushort greaseGroup, bool isPostQuantum)
    {
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), 0x0033);
        offset += 2;

        var extLengthPos = offset;
        offset += 2;

        var listLengthPos = offset;
        offset += 2;

        //ведущая grease-доля совпадает с grease в supported_groups по rfc 8446
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), greaseGroup);
        offset += 2;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), 1);
        offset += 2;
        buffer[offset++] = 0x00;

        if (isPostQuantum)
        {
            BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), 0x11ec);
            offset += 2;
            const ushort pqKeyShareLen = 1216;
            BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), pqKeyShareLen);
            offset += 2;
            RandomNumberGenerator.Fill(buffer.AsSpan(offset, pqKeyShareLen));
            offset += pqKeyShareLen;
        }

        //классическая x25519 доля идет следом как в реальном chrome 155
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), 0x001d);
        offset += 2;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), 32);
        offset += 2;
        RandomNumberGenerator.Fill(buffer.AsSpan(offset, 32));
        offset += 32;

        var listLength = offset - listLengthPos - 2;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(listLengthPos, 2), (ushort)listLength);

        var extLength = offset - extLengthPos - 2;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(extLengthPos, 2), (ushort)extLength);
    }

    private static void WriteSupportedVersions(byte[] buffer, ref int offset)
    {
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), 0x002b);
        offset += 2;

        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), 7);
        offset += 2;

        buffer[offset++] = 6;
        var greaseVer = TlsGreaseHelper.GetRandomGrease();
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), greaseVer);
        offset += 2;

        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), 0x0304);
        offset += 2;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), 0x0303);
        offset += 2;
    }

    private static void WritePadding(byte[] buffer, ref int offset, int paddingLen)
    {
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), 0x0015);
        offset += 2;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), (ushort)paddingLen);
        offset += 2;
        buffer.AsSpan(offset, paddingLen).Clear();
        offset += paddingLen;
    }
}
