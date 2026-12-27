using System;
using System.Collections.Generic;
using System.Text;

namespace ZapretUI.Core
{
    public enum LogLevel
    {
        Info,
        Ok,
        Warn,
        Error
    }

    public sealed class LogEntry
    {
        public DateTime Time;
        public LogLevel Level;
        public string Message;

        public LogEntry(DateTime time, LogLevel level, string message)
        {
            Time = time;
            Level = level;
            Message = message;
        }

        public string FormatLine()
        {
            string tag;
            switch (Level)
            {
                case LogLevel.Ok: tag = "УСПЕХ"; break;
                case LogLevel.Warn: tag = "ВНИМ."; break;
                case LogLevel.Error: tag = "ОШИБКА"; break;
                default: tag = "ИНФО "; break;
            }
            return string.Format("[{0:HH:mm:ss}] [{1}] {2}", Time, tag, Message);
        }
    }

    public sealed class RingLog
    {
        private readonly object _sync = new object();
        private readonly LogEntry[] _buffer;
        private int _head;
        private int _count;

        public event Action EntryAdded;

        public RingLog(int capacity)
        {
            if (capacity < 32) capacity = 32;
            _buffer = new LogEntry[capacity];
        }

        public int Count
        {
            get
            {
                lock (_sync) { return _count; }
            }
        }

        public void Write(LogLevel level, string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            lock (_sync)
            {
                int idx = (_head + _count) % _buffer.Length;
                if (_count == _buffer.Length)
                {
                    _head = (_head + 1) % _buffer.Length;
                }
                else
                {
                    _count++;
                }
                _buffer[idx] = new LogEntry(DateTime.Now, level, message);
            }
            Action handler = EntryAdded;
            if (handler != null) handler();
        }

        public void Info(string message) { Write(LogLevel.Info, message); }
        public void Ok(string message) { Write(LogLevel.Ok, message); }
        public void Warn(string message) { Write(LogLevel.Warn, message); }
        public void Error(string message) { Write(LogLevel.Error, message); }

        public void Clear()
        {
            lock (_sync)
            {
                _head = 0;
                _count = 0;
                Array.Clear(_buffer, 0, _buffer.Length);
            }
            Action handler = EntryAdded;
            if (handler != null) handler();
        }

        public List<LogEntry> Snapshot(LogLevel? minFilter)
        {
            lock (_sync)
            {
                var list = new List<LogEntry>(_count);
                for (int i = 0; i < _count; i++)
                {
                    LogEntry e = _buffer[(_head + i) % _buffer.Length];
                    if (e != null && (!minFilter.HasValue || e.Level == minFilter.Value))
                    {
                        list.Add(e);
                    }
                }
                return list;
            }
        }

        public string FormatAll(LogLevel? filter)
        {
            List<LogEntry> items = Snapshot(filter);
            var sb = new StringBuilder(items.Count * 80);
            for (int i = 0; i < items.Count; i++)
            {
                sb.AppendLine(items[i].FormatLine());
            }
            return sb.ToString();
        }
    }
}
