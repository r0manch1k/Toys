using UnityEngine;
using System;
using Unity.Barracuda;
using System.IO;

/// <summary>
/// Управляет нейронной сетью через Barracuda.
/// </summary>
public class NeuralNetwork : IDisposable
{
    private IWorker worker;
    private Model runtimeModel;
    public bool IsLoaded { get; private set; } = false;
    private readonly string modelSavePath;

    public NeuralNetwork(string modelPath)
    {
        modelSavePath = Path.Combine(Application.persistentDataPath, modelPath + ".onnx");
        LoadModel();
        if (!IsLoaded) CreateDefaultModel();
    }

    private void LoadModel()
    {
        if (File.Exists(modelSavePath))
        {
            try
            {
                var model = ModelLoader.Load(modelSavePath);
                runtimeModel = model;
                worker = WorkerFactory.CreateWorker(WorkerFactory.Type.ComputePrecompiled, runtimeModel);
                IsLoaded = true;
                Debug.Log("Модель загружена: " + modelSavePath);
            }
            catch (Exception e) { Debug.LogError("Ошибка загрузки модели: " + e.Message); IsLoaded = false; }
        }
        else { IsLoaded = false; }
    }

    public void CreateDefaultModel()
    {
        Debug.Log("Создание новой модели...");
        var modelBuilder = new ModelBuilder();
        modelBuilder.Input("obs", new TensorShape(1, 11));
        modelBuilder.Dense("obs", "layer1", 256);
        modelBuilder.Dense("layer1", "layer2", 256);
        modelBuilder.Dense("layer2", "action", 5);
        modelBuilder.Softmax("action", "output");
        runtimeModel = modelBuilder.Build();
        worker = WorkerFactory.CreateWorker(WorkerFactory.Type.ComputePrecompiled, runtimeModel);
        IsLoaded = true;
        Debug.Log("Новая модель создана.");
    }

    public float[] Predict(float[] observations)
    {
        if (!IsLoaded) { Debug.LogError("Модель не загружена!"); return new float[5]; }
        using (var inputTensor = new Tensor(1, 11, observations))
        {
            worker.Execute(inputTensor);
            var outputTensor = worker.PeekOutput();
            var results = outputTensor.AsFloats();
            return results;
        }
    }

    public void SaveModel()
    {
        if (runtimeModel != null)
        {
            Debug.LogWarning("Сохранение модели из Barracuda напрямую не поддерживается.");
        }
    }

    public void Dispose()
    {
        worker?.Dispose();
    }
}
