namespace SharpJaad
{
    public class AdtsHeader
    {
        /*
        # ADTS:
          https://wiki.multimedia.cx/index.php/ADTS

        Each AAC frame in HLS is prefixed with one of these 7-byte ADTS headers (a 9-byte header is also an option, and simply adds a CRC value to the end).
        When we read the frames out of the MP4 file, we must prefix them each of them with the appropriate header before serving them.

        The header is _mostly_ fixed values, with the exception of the Frame Length.

        The tables below use break down a header with the value "0xfff150802f5ffc" which corresponds to a 371 byte AAC frame
        (378 bytes including the ADTS header itself).

        Fixed Header:

        ┌───────────────────────┬──────┬──────────────┬────────────────────────────────────────────────────────────────┐
        │ Field                 │ Bits │ Binary Value │ Interpretation                                                 │
        ├───────────────────────┼──────┼──────────────┼────────────────────────────────────────────────────────────────┤
        │ Syncword              │ 12   │ 111111111111 │ 0xFFF. Correctly identifies the start of the frame.            │
        │ ID                    │ 1    │ 0            │ MPEG-4                                                         │
        │ Layer                 │ 2    │ 00           │ AAC frames always have this set to 00.                         │
        │ Protection Absent     │ 1    │ 1            │ True. There is no CRC checksum in this header.                 │
        │ Profile               │ 2    │ 01           │ AAC LC (Low Complexity). The value 1 corresponds to profile 2. │
        │ Sampling Freq. Index  │ 4    │ 0100         │ Index 4, which corresponds to 44100 Hz.                        │
        │ Private Bit           │ 1    │ 0            │ False. Not used.                                               │
        │ Channel Configuration │ 3    │ 010          │ 2 Channels (Stereo).                                           │
        │ Original/Copy         │ 1    │ 0            │ Copy. The content is a copy of the original.                   │
        │ Home                  │ 1    │ 0            │ False. Not a "home" copy.                                      │
        └───────────────────────┴──────┴──────────────┴────────────────────────────────────────────────────────────────┘

        Variable Header:

        ┌──────────────────────┬──────┬───────────────┬───────────────────────────────────────────────────────────────────────────────┐
        │ Field                │ Bits │ Binary Value  │ Interpretation                                                                │
        ├──────────────────────┼──────┼───────────────┼───────────────────────────────────────────────────────────────────────────────┤
        │ Copyright ID Bit     │ 1    │ 0             │ False.                                                                        │
        │ Copyright ID Start   │ 1    │ 0             │ False.                                                                        │
        │ Frame Length         │ 13   │ 0000101111010 │ 378 bytes. This is the total length of the header + audio data.               │
        │ ADTS Buffer Fullness │ 11   │ 11111111111   │ 2047 (`0x7FF`). This value indicates a variable bitrate (VBR) stream.         │
        │ Num Raw Data Blocks  │ 2    │ 00            │ 1 Raw Data Block. The value 0 means there is one raw data block in the frame. │
        └──────────────────────┴──────┴───────────────┴───────────────────────────────────────────────────────────────────────────────┘
        */
        public static byte[] FromLength(long frameLength)
        {
            /// <summary>
            /// Create an ADTS header.
            /// </summary>
            /// <param name="frameLength">The number of bytes in the frame.</param>
            /// <returns>A byte array containing the header data.</returns>
            /// <example>
            /// <code>
            /// var headerData = AdtsHeader.FromLength(371);
            /// </code>
            /// </example>
            if (frameLength <= 0) throw new ArgumentOutOfRangeException(nameof(frameLength), "must be a positive value");

            // The ADTS header is 7 bytes long
            long fullLength = frameLength + 7;

            byte[] adtsHeader = new byte[7];

            // Set profile to <MPEG-4 Audio Object Type> - 1
            // Our Audio Object Type is AAC LC -> 2 (ref: https://wiki.multimedia.cx/index.php/MPEG-4_Audio#Audio_Object_Types)
            const int profile = 1;
            const int sampleFrequencyIndex = 4; // 44100 Hz
            const int channelConfig = 2; // 2 Channels (Stereo)
            const bool protectionAbsent = true;

            // --- Fixed Header ---
            // Syncword: 12 bits (all 1s)
            adtsHeader[0] = 0xFF;
            adtsHeader[1] = 0xF0;

            // ID: 1 bit (0 for MPEG-4)
            // Layer: 2 bits (always 00)
            // Protection Absent: 1 bit
            if (protectionAbsent)
            {
                adtsHeader[1] |= 0x01;
            }

            // Profile: 2 bits
            // Sampling Frequency Index: 4 bits
            // Private Bit: 1 bit (0)
            // Channel Configuration: 1st bit of 3
            adtsHeader[2] = (byte)(((profile) << 6) | (sampleFrequencyIndex << 2) | ((channelConfig >> 2) & 0x01));

            // --- Variable Header ---
            // Channel Configuration: 2nd and 3rd bit of 3
            // Original/Copy: 1 bit (0)
            // Home: 1 bit (0)
            // Copyright ID Bit: 1 bit (0)
            // Copyright ID Start: 1 bit (0)
            // Frame Length: 1st and 2nd bit of 13
            adtsHeader[3] = (byte)(((channelConfig & 0x03) << 6) | ((int)(fullLength & 0x1800) >> 11));

            // Frame Length: 3rd to 10th bit of 13
            adtsHeader[4] = (byte)((fullLength & 0x7F8) >> 3);

            // Frame Length: 11th to 13th bit of 13
            // ADTS Buffer Fullness: 1st to 5th bit of 11 (all 1s for VBR)
            adtsHeader[5] = (byte)(((fullLength & 0x07) << 5) | 0x1F);

            // ADTS Buffer Fullness: 6th to 11th bit of 11 (all 1s for VBR)
            // Number of Raw Data Blocks in Frame: 2 bits (0, meaning 1 block)
            adtsHeader[6] = 0xFC;

            return adtsHeader;
        }
    }
}