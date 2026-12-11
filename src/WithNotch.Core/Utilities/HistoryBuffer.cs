namespace WithNotch.Core.Utilities;

/// <summary>Buffer circular de tamaño fijo para series temporales ligeras.</summary>
public sealed class HistoryBuffer
{
    private readonly double[] _buffer;
    private int _next;
    private int _count;

    public HistoryBuffer(int capacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity));
        }

        _buffer = new double[capacity];
    }

    public int Capacity => _buffer.Length;

    public int Count => _count;

    public void Add(double value)
    {
        _buffer[_next] = double.IsFinite(value) ? value : 0;
        _next = (_next + 1) % _buffer.Length;
        if (_count < _buffer.Length)
        {
            _count++;
        }
    }

    public double[] Snapshot()
    {
        var result = new double[_count];
        var start = (_next - _count + _buffer.Length) % _buffer.Length;
        for (var i = 0; i < _count; i++)
        {
            result[i] = _buffer[(start + i) % _buffer.Length];
        }

        return result;
    }

    public void Clear()
    {
        _next = 0;
        _count = 0;
    }
}
