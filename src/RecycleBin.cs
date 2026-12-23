using System;
using System.IO;
using System.Runtime.InteropServices;

static class Bin
{
    [ComImport, Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Operation
    {
        // Unused COM slots preserve vtable order. Only call methods with full signatures.
        void Advise();
        void Unadvise();
        void SetOperationFlags(uint flags);
        void SetProgressMessage();
        void SetProgressDialog();
        void SetProperties();
        void SetOwnerWindow(IntPtr hwnd);
        void ApplyPropertiesToItem();
        void ApplyPropertiesToItems();
        void RenameItem();
        void RenameItems();
        void MoveItem();
        void MoveItems();
        void CopyItem();
        void CopyItems();
        void DeleteItem(IntPtr item, [MarshalAs(UnmanagedType.Interface)] IGuard sink);
        void DeleteItems();
        void NewItem();
        void PerformOperations();
        void GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)] out bool aborted);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false, ExactSpelling = true)]
    static extern void SHCreateItemFromParsingName(string path, IntPtr ctx, ref Guid id, out IntPtr item);
    public static void Recycle(string p)
    {
        Guid id = new Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE");
        IntPtr item = IntPtr.Zero;
        var op = (Operation)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("3AD05575-8857-4850-9277-11B85BDB8E09")));
        try
        {
            SHCreateItemFromParsingName(p, IntPtr.Zero, ref id, out item);
            // Request recycling and abort on failure. The sink also blocks permanent deletion.
            op.SetOperationFlags(0x80000 | 0x4000 | 0x400 | 4 | 0x40 | 0x10 | 0x100000);
            var guard = new Guard();
            op.DeleteItem(item, guard);
            op.PerformOperations();
            bool aborted;
            op.GetAnyOperationsAborted(out aborted);
            if (!guard.Recycled || aborted || File.Exists(p) || Directory.Exists(p))
                throw new IOException(Lang.Text("RecycleError"));
        }
        finally
        {
            if (item != IntPtr.Zero)
                Marshal.Release(item);
            Marshal.FinalReleaseComObject(op);
        }
    }
}

[ComVisible(true), Guid("04B0F1A7-9490-44BC-96E1-4296A31252E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IGuard
{
    void StartOperations();
    void FinishOperations(int result);
    void PreRenameItem(uint f, IntPtr a, IntPtr b);
    void PostRenameItem(uint f, IntPtr a, IntPtr b, int hr, IntPtr c);
    void PreMoveItem(uint f, IntPtr a, IntPtr b, IntPtr c);
    void PostMoveItem(uint f, IntPtr a, IntPtr b, IntPtr c, int hr, IntPtr d);
    void PreCopyItem(uint f, IntPtr a, IntPtr b, IntPtr c);
    void PostCopyItem(uint f, IntPtr a, IntPtr b, IntPtr c, int hr, IntPtr d);
    [PreserveSig]
    int PreDeleteItem(uint f, IntPtr a);
    void PostDeleteItem(uint f, IntPtr a, int hr, IntPtr bin);
    void PreNewItem(uint f, IntPtr a, IntPtr b);
    void PostNewItem(uint f, IntPtr a, IntPtr b, IntPtr c, uint attr, int hr, IntPtr d);
    void UpdateProgress(uint total, uint done);
    void ResetTimer();
    void PauseTimer();
    void ResumeTimer();
}

[ComVisible(true), ClassInterface(ClassInterfaceType.None)]
public class Guard : IGuard
{
    public bool Recycled;
    public void StartOperations()
    {
    }

    public void FinishOperations(int result)
    {
    }

    public void PreRenameItem(uint f, IntPtr a, IntPtr b)
    {
    }

    public void PostRenameItem(uint f, IntPtr a, IntPtr b, int hr, IntPtr c)
    {
    }

    public void PreMoveItem(uint f, IntPtr a, IntPtr b, IntPtr c)
    {
    }

    public void PostMoveItem(uint f, IntPtr a, IntPtr b, IntPtr c, int hr, IntPtr d)
    {
    }

    public void PreCopyItem(uint f, IntPtr a, IntPtr b, IntPtr c)
    {
    }

    public void PostCopyItem(uint f, IntPtr a, IntPtr b, IntPtr c, int hr, IntPtr d)
    {
    }

    public int PreDeleteItem(uint f, IntPtr a)
    {
        return (f & 0x80) != 0 ? 0 : unchecked((int)0x80004004);
    }

    public void PostDeleteItem(uint f, IntPtr a, int hr, IntPtr bin)
    {
        Recycled = hr >= 0 && bin != IntPtr.Zero;
    }

    public void PreNewItem(uint f, IntPtr a, IntPtr b)
    {
    }

    public void PostNewItem(uint f, IntPtr a, IntPtr b, IntPtr c, uint attr, int hr, IntPtr d)
    {
    }

    public void UpdateProgress(uint total, uint done)
    {
    }

    public void ResetTimer()
    {
    }

    public void PauseTimer()
    {
    }

    public void ResumeTimer()
    {
    }
}
