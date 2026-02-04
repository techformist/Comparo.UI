using System;
using Comparo.Core.DiffModels;

namespace Comparo.UI.Common.Controls;

public class DiffNavigator
{
    private SideBySideModel? _model;
    private int _currentIndex;
    private int _totalCount;

    public int CurrentIndex
    {
        get => _currentIndex;
        private set
        {
            if (_currentIndex != value)
            {
                _currentIndex = value;
                CurrentIndexChanged?.Invoke(this, _currentIndex);
            }
        }
    }

    public int TotalCount
    {
        get => _totalCount;
        private set
        {
            if (_totalCount != value)
            {
                _totalCount = value;
                CountChanged?.Invoke(this, _totalCount);
            }
        }
    }

    public event EventHandler<int>? CurrentIndexChanged;
    public event EventHandler<int>? CountChanged;

    public DiffNavigator()
    {
        _currentIndex = -1;
        _totalCount = 0;
    }

    public void SetModel(SideBySideModel? model)
    {
        _model = model;
        TotalCount = model?.TotalChanges ?? 0;
        CurrentIndex = TotalCount > 0 ? 0 : -1;
    }

    public void NavigateNext()
    {
        if (_model == null || TotalCount == 0)
            return;

        if (CurrentIndex < TotalCount - 1)
        {
            CurrentIndex++;
        }
    }

    public void NavigatePrevious()
    {
        if (_model == null || TotalCount == 0)
            return;

        if (CurrentIndex > 0)
        {
            CurrentIndex--;
        }
    }

    public void NavigateTo(int index)
    {
        if (_model == null || TotalCount == 0)
            return;

        if (index >= 0 && index < TotalCount)
        {
            CurrentIndex = index;
        }
    }

    public bool CanNavigateNext()
    {
        return _model != null && CurrentIndex < TotalCount - 1;
    }

    public bool CanNavigatePrevious()
    {
        return _model != null && CurrentIndex > 0;
    }

    public void Reset()
    {
        CurrentIndex = -1;
        TotalCount = 0;
    }
}