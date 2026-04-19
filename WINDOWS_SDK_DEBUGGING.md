# Windows SDK Loading - Debugging Guide

## What Changed

I've updated the `InitializeSDK()` method to log detailed diagnostic information to help us identify why the SDK is not loading on Windows.

### New Logging Features:

The code now tries multiple methods:

1. **Method 1**: `Assembly.Load()` - Simple name loading
2. **Method 2**: `Assembly.LoadFrom()` - Direct file path loading
3. **Method 3**: App directory search - Check local bin folders

Each step prints diagnostic output to the console.

---

## How to Debug on Windows

### Step 1: Run the App
1. Open the updated project in Visual Studio
2. Run in Debug mode (F5)
3. Open the **Debug Output** window:
   - **Debug ? Windows ? Output**
4. The app will load and print diagnostics immediately

### Step 2: Check Diagnostic Output

Look for lines like:
```
? SDK loaded via Assembly.Load()
? SDK types found successfully
```

Or error messages:
```
? Assembly.Load failed: Could not find assembly
? SDK DLL not found at: ...
? SDK initialization error: ...
```

### Step 3: Click "Scan for Devices" on Windows

When you click the button:
- If SDK loaded: ? App will scan for devices
- If SDK failed: ?? App will show "SDK Not Available"

---

## Possible Reasons SDK Fails on Windows

1. **DLL Path Issue**
   - Relative path in `.csproj` doesn't resolve at runtime
   - App running directory is different from expected

2. **Missing Dependency**
   - PalmSens.Core.Simplified depends on other DLLs
   - One of the dependencies is missing

3. **Architecture Mismatch**
   - DLL compiled for x86, app running x64 (or vice versa)
   - .NET version mismatch

4. **Assembly Not in Bin**
   - DLL not copied to build output during build
   - Need to check the `.csproj` configuration

---

## What to Look For in Debug Output

### If You See:
```
? SDK loaded via Assembly.Load()
? SDK types found successfully
```
? **Good!** SDK is loading correctly. If scan still fails, it's a different issue.

### If You See:
```
? Assembly.Load failed: Could not find assembly 'PalmSens.Core.Simplified'
Trying to load from: C:\Users\saiet\Downloads\maui-1.2.3\...
? SDK DLL found at: C:\Users\saiet\Downloads\maui-1.2.3\...
? SDK loaded via Assembly.LoadFrom()
```
? **SDK found in alternate location!** This is fine, it means the .csproj path isn't working but we found it anyway.

### If You See:
```
? Assembly.Load failed: ...
Trying to load from: C:\Users\saiet\Downloads\...
? SDK DLL not found at: ...
Searching in app directory: ...
? SDK DLL not found in app directory: ...
? Failed to load SDK assembly
```
? **SDK not found anywhere!** Check:
- Is the DLL at the path in the error message?
- Is it the right version (.NET 9.0)?
- Do you have permission to read it?

---

## Next Action

**Please:**

1. Run the Windows app in Debug mode
2. Open the Output window
3. Take a screenshot or copy the diagnostic output
4. Share what you see

This will tell us exactly why the SDK isn't loading, and we can fix it accordingly.

---

## Common Fixes

### If DLL Path is Wrong:
```xml
<!-- Update .csproj with correct path -->
<Reference Include="PalmSens.Core.Simplified">
  <HintPath>CORRECT_PATH_HERE</HintPath>
</Reference>
```

### If DLL is Missing:
- Copy it to the project's bin folder
- Or copy it to the app's working directory

### If Dependencies are Missing:
- Check what other DLLs are needed
- Copy them alongside PalmSens.Core.Simplified.dll

---

## Summary

? **Code Updated**: InitializeSDK() now has detailed logging  
? **Next Step**: Run on Windows and share the debug output  
?? **Goal**: Identify exactly where the SDK loading fails  
?? **Result**: Fix the specific issue blocking device scanning on Windows  

**Please run the app and share the debug output!**
