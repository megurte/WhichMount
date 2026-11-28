using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;
using WhichMount.ComponentInjector;

namespace WhichMount.Models;

[InjectFields]
public class CacheContainer : IPluginComponent, IInitializable
{
    private const string MountListResource = "WhichMount.Resources.MountList.csv";
    private static readonly TargetData[] Columns = Enum.GetValues<TargetData>();

    [Inject] private IDataManager _dataManager;

    public List<MountModel> MountModels => _mountModelList;
    
    private HashSet<uint> _bgmMountCache = [];
    private readonly Dictionary<uint, Dictionary<TargetData, string>> _tableData = new();
    private readonly List<MountModel> _mountModelList = new();
    private readonly Dictionary<uint, MountModel> _mountsById = new();

    public void Initialize()
    {
        LoadTableData();
        InitCachedData();
    }

    private void InitCachedData()
    {
        var sheet = _dataManager.GetExcelSheet<Mount>();

        _bgmMountCache = sheet.GroupBy(mount => mount.RideBGM.RowId)
                              .Where(group => group.Count() == 1)
                              .Select(group => group.First().RowId)
                              .ToHashSet();
        
        foreach (var mount in sheet)
        {
            var model = new MountModel(_dataManager, this, mount.RowId, "N/A");
            if (!model.TryInitData()) continue;

            _mountModelList.Add(model);
            _mountsById[model.Id] = model;
        }
    }

    private void LoadTableData()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(MountListResource);
        if (stream is not { CanRead: true }) return;

        using var reader = new StreamReader(stream);
        while (reader.ReadLine() is { } line)
        {
            var columns = line.Split('|');
            if (columns.Length <= (int)TargetData.Id) continue;
            if (!uint.TryParse(columns[(int)TargetData.Id], out var id)) continue;

            var row = new Dictionary<TargetData, string>(Columns.Length);
            foreach (var type in Columns)
            {
                if ((int)type < columns.Length)
                    row[type] = columns[(int)type];
            }

            _tableData.TryAdd(id, row);
        }
    }

    public string GetCachedData(uint mountId, TargetData targetData)
        => _tableData.TryGetValue(mountId, out var data) && data.TryGetValue(targetData, out var value) 
               ? value 
               : "Unknown";

    public bool TryGetMount(uint mountId, out MountModel mount) => _mountsById.TryGetValue(mountId, out mount!);

    public MountModel? FindMount(uint mountId) => _mountsById.GetValueOrDefault(mountId);

    public bool HasUniqueMusic(uint mountId) => _bgmMountCache.Contains(mountId);

    public void Release()
    {
        _bgmMountCache.Clear();
        _tableData.Clear();
        _mountModelList.Clear();
        _mountsById.Clear();
    }
}
