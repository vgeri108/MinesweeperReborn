using Android.Content;
using Android.OS;
using System;
using System.Collections.Generic;
using System.Text;

namespace MinesweeperReborn
{
    internal class VibrationHelper
    {
        public static void Vibrate(int milliseconds = 500)
        {
            if (milliseconds <= 0) return;

            var context = global::Android.App.Application.Context;

            if (OperatingSystem.IsAndroidVersionAtLeast(31))
            {
                var manager = (VibratorManager?)context.GetSystemService(Context.VibratorManagerService);
                manager?.DefaultVibrator?.Vibrate(VibrationEffect.CreateOneShot(milliseconds, VibrationEffect.DefaultAmplitude));
            }
            else if (OperatingSystem.IsAndroidVersionAtLeast(26))
            {
                var vibrator = (Vibrator?)context.GetSystemService(Context.VibratorService);
                vibrator?.Vibrate(VibrationEffect.CreateOneShot(milliseconds, VibrationEffect.DefaultAmplitude));
            }
            else
            {
                var vibrator = (Vibrator?)context.GetSystemService(Context.VibratorService);

                vibrator?.Vibrate(milliseconds);

            }
        }
    }
}
