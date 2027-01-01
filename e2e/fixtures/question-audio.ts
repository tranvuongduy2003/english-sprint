export function createQuestionAudio(frequency: number): Buffer {
  const sampleRate = 8_000;
  const seconds = 12;
  const samples = sampleRate * seconds;
  const bytesPerSample = 2;
  const dataLength = samples * bytesPerSample;
  const wav = Buffer.alloc(44 + dataLength);

  wav.write("RIFF", 0);
  wav.writeUInt32LE(36 + dataLength, 4);
  wav.write("WAVE", 8);
  wav.write("fmt ", 12);
  wav.writeUInt32LE(16, 16);
  wav.writeUInt16LE(1, 20);
  wav.writeUInt16LE(1, 22);
  wav.writeUInt32LE(sampleRate, 24);
  wav.writeUInt32LE(sampleRate * bytesPerSample, 28);
  wav.writeUInt16LE(bytesPerSample, 32);
  wav.writeUInt16LE(8 * bytesPerSample, 34);
  wav.write("data", 36);
  wav.writeUInt32LE(dataLength, 40);

  for (let sample = 0; sample < samples; sample++) {
    const amplitude = Math.sin((2 * Math.PI * frequency * sample) / sampleRate);
    wav.writeInt16LE(Math.round(amplitude * 2_000), 44 + sample * bytesPerSample);
  }

  return wav;
}
