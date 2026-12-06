namespace PLang.Modules.IrohModule
{
	/// <summary>A file to send: where it is, the name the peer saves it under (a path with / for a file in a folder) and its size.</summary>
	public record SendFile(string Path, string Name, long Size);

	/// <summary>
	/// The bytes of several files one after the other, in the order they are described in the command. Sent and the
	/// current file can be read from another thread while the stream is being read, to report progress.
	/// </summary>
	public sealed class SendFilesStream : Stream
	{
		private readonly IReadOnlyList<SendFile> files;
		private FileStream? current;
		private int index = -1;
		private long sent;

		public SendFilesStream(IReadOnlyList<SendFile> files)
		{
			this.files = files;
			Total = files.Sum(p => p.Size);
		}

		public long Total { get; }
		public int FileCount => files.Count;
		public long Sent => Interlocked.Read(ref sent);

		/// <summary>The file being sent, 1 for the first. 0 before anything is sent.</summary>
		public int FileNumber => Volatile.Read(ref index) + 1;
		public string? FileName => files.Count == 0 ? null : files[Math.Clamp(Volatile.Read(ref index), 0, files.Count - 1)].Name;

		public override int Read(byte[] buffer, int offset, int count)
		{
			while (true)
			{
				if (current == null)
				{
					int next = index + 1;
					if (next >= files.Count) return 0;

					current = new FileStream(files[next].Path, FileMode.Open, FileAccess.Read, FileShare.Read);
					Volatile.Write(ref index, next);
				}

				int read = current.Read(buffer, offset, count);
				if (read > 0)
				{
					Interlocked.Add(ref sent, read);
					return read;
				}
				current.Dispose();
				current = null;
			}
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing) current?.Dispose();
			base.Dispose(disposing);
		}

		public override bool CanRead => true;
		public override bool CanSeek => false;
		public override bool CanWrite => false;
		public override long Length => Total;
		public override long Position { get => Sent; set => throw new NotSupportedException(); }
		public override void Flush() { }
		public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
		public override void SetLength(long value) => throw new NotSupportedException();
		public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
	}
}
