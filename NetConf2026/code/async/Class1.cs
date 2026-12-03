using System.Threading.Tasks;

public class C {
    public async Task<int> M() {
        await Task.Delay(0);
        return 42;
    }
}
