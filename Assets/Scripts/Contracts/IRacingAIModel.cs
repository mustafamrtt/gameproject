public enum MoveAction
{
    StraightThrottle = 0,
    SlightLeft = 1,
    SlightRight = 2,
    HardLeftBrake = 3,
    HardRightBrake = 4
}

public enum SkillAction
{
    None = 0,
    Skill_1 = 1,
    Skill_2 = 2,
    Skill_3 = 3
}

public interface IRacingAIModel
{
    // Dışarıdan okunabilir bir StateSize yazmalısın.
    int StateSize { get; }

    // Bir Predict fonksiyonu oluştur;
    //  mevcut sensör verisini (state) ve eğitim durumunu (isTraining) alıp
    //  (MoveAction, SkillAction) tipinde karar döndürsün.
    (MoveAction move, SkillAction skill) Predict(float[] state, bool isTraining);

    // Bir StepFeedback fonksiyonu oluştur;
    //  önceki durum (state), uygulanan aksiyonlar (move, skill), alınan ödül (reward),
    //  yeni durum (nextState) ve denemenin bitip bitmediğini (done) alıp
    //  deneyimi kaydetmeli ve modelin ağırlıklarını güncellemelidir.
    void StepFeedback(
        float[] state,
        MoveAction move, SkillAction skill,
        float reward, float[] nextState, bool done);

    // Bir LoadWeights fonksiyonu oluştur;
    //  JSON formatında gelen ön eğitimli ağırlıkları okuyup modele yüklemelidir.
    void LoadWeights(string jsonContent);

    // Bir ExportWeights fonksiyonu oluştur;
    //  modelin mevcut ağırlıklarını JSON formatına çevirip string olarak döndürmelidir.
    string ExportWeights();

    // Bir ResetRandomWeights fonksiyonu oluştur;
    //  eğitimsiz mod için model ağırlıklarını rastgele değerlerle sıfırdan başlatmalı
    //  ve varsa eğitim belleğini (replay buffer / epsilon) sıfırlamalıdır.
    void ResetRandomWeights();
}