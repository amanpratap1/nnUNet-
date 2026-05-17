import os

# paths
input_folder = r"D:\test\nnUNet_test"
output_folder = r"D:\test\nnUNet_output"

# run nnUNet
command = f"nnUNetv2_predict -i {input_folder} -o {output_folder} -d Dataset001_BrainTumor -c 2d -f 0 -chk checkpoint_best.pth -device cpu"

print("Running nnUNet...")
os.system(command)

print("Done!")