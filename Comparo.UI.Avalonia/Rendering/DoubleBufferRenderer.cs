using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using System;

namespace Comparo.UI.Common.Rendering;

public class DoubleBufferRenderer
{
    private RenderTargetBitmap? _frontBuffer;
    private RenderTargetBitmap? _backBuffer;

    public RenderTargetBitmap? FrontBuffer => _frontBuffer;
    public RenderTargetBitmap? BackBuffer => _backBuffer;

    public int Width { get; private set; }
    public int Height { get; private set; }

    public DoubleBufferRenderer()
    {
    }

    public DoubleBufferRenderer(int width, int height)
    {
        Initialize(width, height);
    }

    public void Initialize(int width, int height)
    {
        if (width <= 0 || height <= 0)
            throw new ArgumentOutOfRangeException(nameof(width), "Width and height must be greater than zero");

        Width = width;
        Height = height;

        _frontBuffer = new RenderTargetBitmap(new PixelSize(width, height), new Vector(96, 96));
        _backBuffer = new RenderTargetBitmap(new PixelSize(width, height), new Vector(96, 96));
    }

    public void SwapBuffers()
    {
        if (_frontBuffer == null || _backBuffer == null)
            throw new InvalidOperationException("Buffers not initialized. Call Initialize first.");

        var temp = _frontBuffer;
        _frontBuffer = _backBuffer;
        _backBuffer = temp;
    }

    public void RenderToBackBuffer(Func<RenderTargetBitmap, bool> renderFunc)
    {
        if (_backBuffer == null)
            throw new InvalidOperationException("Back buffer not initialized. Call Initialize first.");

        renderFunc(_backBuffer);
    }

    public RenderTargetBitmap? GetCurrentBuffer()
    {
        return _frontBuffer;
    }

    public void ClearBackBuffer()
    {
        if (_backBuffer == null)
            throw new InvalidOperationException("Back buffer not initialized. Call Initialize first.");
    }

    public void Resize(int newWidth, int newHeight)
    {
        if (newWidth <= 0 || newHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(newWidth), "Width and height must be greater than zero");

        if (newWidth == Width && newHeight == Height)
            return;

        Initialize(newWidth, newHeight);
    }

    public bool IsInitialized => _frontBuffer != null && _backBuffer != null;
}
