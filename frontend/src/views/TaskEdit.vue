<template>
  <div class="task-edit">
    <el-card>
      <template #header>
        <div class="card-header">
          <el-button type="primary" link @click="goBack">
            <el-icon><ArrowLeft /></el-icon>
            返回
          </el-button>
          <span class="title">{{ isEdit ? '编辑任务' : '创建任务' }}</span>
        </div>
      </template>

      <el-form
        ref="taskFormRef"
        :model="taskForm"
        :rules="formRules"
        label-width="140px"
        class="task-form"
      >
        <!-- 基本信息 -->
        <el-divider content-position="left">基本信息</el-divider>

        <el-row :gutter="20">
          <el-col :span="12">
            <el-form-item label="任务名称" prop="taskName">
              <el-input v-model="taskForm.taskName" placeholder="请输入任务名称" />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="任务组" prop="taskGroup">
              <el-input v-model="taskForm.taskGroup" placeholder="请输入任务组，默认: DEFAULT" />
            </el-form-item>
          </el-col>
        </el-row>

        <el-row :gutter="20">
          <el-col :span="12">
            <el-form-item label="任务类型" prop="taskType">
              <el-radio-group v-model="taskForm.taskType">
                <el-radio :value="0">周期性任务 (Cron)</el-radio>
                <el-radio :value="1">一次性延时任务</el-radio>
              </el-radio-group>
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="优先级" prop="priority">
              <el-slider
                v-model="taskForm.priority"
                :min="1"
                :max="10"
                :marks="sliderMarks"
              />
            </el-form-item>
          </el-col>
        </el-row>

        <!-- 触发配置 -->
        <el-divider content-position="left">触发配置</el-divider>

        <el-form-item label="Cron表达式" v-if="taskForm.taskType === 0" prop="cronExpression">
          <div class="cron-input-group">
            <el-input
              v-model="taskForm.cronExpression"
              placeholder="请输入Cron表达式，如: 0 0 12 * * ?"
              @blur="validateCron"
            />
            <el-button type="primary" @click="showCronHelper">
              <el-icon><MagicStick /></el-icon>
              表达式助手
            </el-button>
          </div>
          <div class="cron-result" v-if="cronChecked">
            <span :class="['result-text', cronValid ? 'valid' : 'invalid']">
              {{ cronValid ? '✓ 表达式有效' : '✗ 表达式无效' }}
            </span>
            <div class="fire-times" v-if="cronValid && nextFireTimes.length > 0">
              <div class="fire-time-label">下次执行时间:</div>
              <div class="fire-time-list">
                <div v-for="(time, index) in nextFireTimes" :key="index" class="fire-time-item">
                  <span class="index">{{ index + 1 }}.</span>
                  <span>{{ formatTime(time) }}</span>
                </div>
              </div>
            </div>
          </div>
          <div class="cron-presets">
            <span class="preset-label">常用表达式:</span>
            <el-tag
              v-for="preset in cronPresets"
              :key="preset.value"
              class="preset-tag"
              effect="plain"
              @click="selectPreset(preset.value)"
            >
              {{ preset.label }}
              <span class="preset-value">{{ preset.value }}</span>
            </el-tag>
          </div>
        </el-form-item>

        <el-form-item
          label="延迟执行时间"
          v-if="taskForm.taskType === 1"
          prop="delaySeconds"
        >
          <el-input-number
            v-model="taskForm.delaySeconds"
            :min="1"
            :max="86400"
            :controls-position="right"
          />
          <span class="form-hint">秒 (最大86400秒=1天)</span>
        </el-form-item>

        <!-- 执行配置 -->
        <el-divider content-position="left">执行配置</el-divider>

        <el-row :gutter="20">
          <el-col :span="12">
            <el-form-item label="目标类名" prop="targetClass">
              <el-input
                v-model="taskForm.targetClass"
                placeholder="完整类名，如: TaskScheduler.Application.Jobs.SampleJobs"
              />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="目标方法名" prop="targetMethod">
              <el-input
                v-model="taskForm.targetMethod"
                placeholder="方法名，如: HelloWorld"
              />
            </el-form-item>
          </el-col>
        </el-row>

        <el-form-item label="任务参数">
          <el-input
            v-model="taskForm.taskParams"
            type="textarea"
            :rows="3"
            placeholder="JSON格式参数数组，如: [\"参数1\", 123]"
          />
          <span class="form-hint">JSON数组格式，将按顺序传递给目标方法</span>
        </el-form-item>

        <el-form-item label="任务描述">
          <el-input
            v-model="taskForm.description"
            type="textarea"
            :rows="2"
            placeholder="请输入任务描述"
          />
        </el-form-item>

        <!-- 高级配置 -->
        <el-divider content-position="left">高级配置</el-divider>

        <el-form-item label="启用失败重试">
          <el-switch v-model="taskForm.enableRetry" />
        </el-form-item>

        <el-row :gutter="20" v-if="taskForm.enableRetry">
          <el-col :span="12">
            <el-form-item label="最大重试次数" prop="maxRetryCount">
              <el-input-number
                v-model="taskForm.maxRetryCount"
                :min="0"
                :max="100"
                :controls-position="right"
              />
              <span class="form-hint">次</span>
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="重试间隔" prop="retryIntervalSeconds">
              <el-input-number
                v-model="taskForm.retryIntervalSeconds"
                :min="1"
                :max="86400"
                :controls-position="right"
              />
              <span class="form-hint">秒</span>
            </el-form-item>
          </el-col>
        </el-row>

        <el-form-item label="集群任务">
          <el-switch v-model="taskForm.isClusterTask" />
          <span class="form-hint">集群环境下启用，避免多节点同时执行同一任务</span>
        </el-form-item>

        <!-- 提交按钮 -->
        <el-form-item>
          <el-button type="primary" :loading="submitting" @click="handleSubmit">
            {{ isEdit ? '保存修改' : '创建任务' }}
          </el-button>
          <el-button @click="goBack">取消</el-button>
        </el-form-item>
      </el-form>
    </el-card>

    <!-- Cron表达式助手对话框 -->
    <el-dialog v-model="cronDialogVisible" title="Cron表达式助手" width="700px">
      <div class="cron-helper">
        <el-form label-width="120px">
          <el-form-item label="秒">
            <el-input v-model="cronBuilder.second" placeholder="*" />
          </el-form-item>
          <el-form-item label="分">
            <el-input v-model="cronBuilder.minute" placeholder="*" />
          </el-form-item>
          <el-form-item label="时">
            <el-input v-model="cronBuilder.hour" placeholder="*" />
          </el-form-item>
          <el-form-item label="日">
            <el-input v-model="cronBuilder.day" placeholder="*" />
          </el-form-item>
          <el-form-item label="月">
            <el-input v-model="cronBuilder.month" placeholder="*" />
          </el-form-item>
          <el-form-item label="周">
            <el-input v-model="cronBuilder.week" placeholder="?" />
          </el-form-item>
        </el-form>

        <div class="cron-result-preview">
          <div class="label">生成的表达式:</div>
          <div class="cron-code">{{ generatedCron }}</div>
        </div>

        <el-button type="primary" @click="useGeneratedCron">使用此表达式</el-button>
      </div>
    </el-dialog>
  </div>
</template>

<script setup>
import { ref, reactive, computed, onMounted } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import api from '@/utils/api'
import { ElMessage } from 'element-plus'
import dayjs from 'dayjs'

const router = useRouter()
const route = useRoute()

const taskFormRef = ref(null)
const submitting = ref(false)
const isEdit = computed(() => !!route.params.id)

// 表单数据
const taskForm = reactive({
  taskName: '',
  taskGroup: 'DEFAULT',
  cronExpression: '',
  taskType: 0,
  delaySeconds: 5,
  targetClass: '',
  targetMethod: '',
  taskParams: '',
  description: '',
  enableRetry: false,
  maxRetryCount: 3,
  retryIntervalSeconds: 60,
  priority: 5,
  isClusterTask: false
})

// 表单验证规则
const formRules = {
  taskName: [
    { required: true, message: '请输入任务名称', trigger: 'blur' },
    { max: 100, message: '长度不能超过100个字符', trigger: 'blur' }
  ],
  taskGroup: [
    { max: 50, message: '长度不能超过50个字符', trigger: 'blur' }
  ],
  cronExpression: [
    { required: true, message: '请输入Cron表达式', trigger: 'blur' }
  ],
  delaySeconds: [
    { required: true, message: '请输入延迟时间', trigger: 'blur' }
  ],
  targetClass: [
    { required: true, message: '请输入目标类名', trigger: 'blur' }
  ],
  targetMethod: [
    { required: true, message: '请输入目标方法名', trigger: 'blur' }
  ]
}

// Cron相关
const cronChecked = ref(false)
const cronValid = ref(false)
const nextFireTimes = ref([])
const cronDialogVisible = ref(false)

const cronBuilder = reactive({
  second: '0',
  minute: '0',
  hour: '12',
  day: '*',
  month: '*',
  week: '?'
})

const generatedCron = computed(() => {
  return `${cronBuilder.second} ${cronBuilder.minute} ${cronBuilder.hour} ${cronBuilder.day} ${cronBuilder.month} ${cronBuilder.week}`
})

const sliderMarks = {
  1: '低',
  5: '中',
  10: '高'
}

const cronPresets = [
  { label: '每秒', value: '* * * * * ?' },
  { label: '每5秒', value: '0/5 * * * * ?' },
  { label: '每分钟', value: '0 * * * * ?' },
  { label: '每小时', value: '0 0 * * * ?' },
  { label: '每天12点', value: '0 0 12 * * ?' },
  { label: '每周一10点', value: '0 0 10 ? * 2' },
  { label: '每月1号', value: '0 0 0 1 * ?' }
]

const formatTime = (time) => {
  if (!time) return '-'
  return dayjs(time).format('YYYY-MM-DD HH:mm:ss')
}

const goBack = () => {
  router.push('/tasks')
}

const validateCron = async () => {
  if (!taskForm.cronExpression) {
    cronChecked.value = false
    return
  }

  cronChecked.value = true
  try {
    const response = await api.get('/api/task/validate-cron', {
      params: { expression: taskForm.cronExpression }
    })
    if (response.data.success) {
      cronValid.value = response.data.data.isValid
      nextFireTimes.value = response.data.data.nextFireTimes || []
    }
  } catch (error) {
    cronValid.value = false
  }
}

const selectPreset = (value) => {
  taskForm.cronExpression = value
  validateCron()
}

const showCronHelper = () => {
  cronDialogVisible.value = true
}

const useGeneratedCron = () => {
  taskForm.cronExpression = generatedCron.value
  cronDialogVisible.value = false
  validateCron()
}

// 加载任务数据（编辑模式）
const loadTaskData = async () => {
  if (!route.params.id) return

  try {
    const response = await api.get(`/api/task/${route.params.id}`)
    if (response.data.success) {
      const data = response.data.data
      Object.assign(taskForm, data)
    }
  } catch (error) {
    ElMessage.error('加载任务数据失败')
    goBack()
  }
}

// 提交表单
const handleSubmit = async () => {
  if (!taskFormRef.value) return

  try {
    await taskFormRef.value.validate()
    submitting.value = true

    if (isEdit.value) {
      // 更新任务
      await api.put(`/api/task/${route.params.id}`, taskForm)
      ElMessage.success('任务更新成功')
    } else {
      // 创建任务
      await api.post('/api/task', taskForm)
      ElMessage.success('任务创建成功')
    }

    goBack()
  } catch (error) {
    console.error('提交失败:', error)
  } finally {
    submitting.value = false
  }
}

onMounted(() => {
  if (isEdit.value) {
    loadTaskData()
  }
})
</script>

<style lang="scss" scoped>
.task-edit {
  .card-header {
    display: flex;
    align-items: center;
    gap: 16px;

    .title {
      font-size: 16px;
      font-weight: bold;
    }
  }

  .task-form {
    max-width: 900px;
  }

  .form-hint {
    margin-left: 12px;
    color: #909399;
    font-size: 12px;
  }

  .cron-input-group {
    display: flex;
    gap: 12px;

    .el-input {
      flex: 1;
    }
  }

  .cron-result {
    margin-top: 8px;

    .result-text {
      font-weight: bold;

      &.valid {
        color: #67c23a;
      }

      &.invalid {
        color: #f56c6c;
      }
    }
  }

  .fire-times {
    margin-top: 8px;

    .fire-time-label {
      font-size: 12px;
      color: #909399;
      margin-bottom: 4px;
    }

    .fire-time-list {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
    }

    .fire-time-item {
      padding: 4px 12px;
      background-color: #f5f7fa;
      border-radius: 4px;
      font-family: 'Consolas', monospace;
      font-size: 12px;

      .index {
        color: #909399;
        margin-right: 4px;
      }
    }
  }

  .cron-presets {
    margin-top: 12px;
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 8px;

    .preset-label {
      font-size: 12px;
      color: #909399;
    }

    .preset-tag {
      cursor: pointer;
      transition: all 0.2s;
      display: flex;
      flex-direction: column;
      align-items: flex-start;

      &:hover {
        transform: scale(1.05);
      }

      .preset-value {
        font-size: 10px;
        font-family: 'Consolas', monospace;
        opacity: 0.7;
        margin-top: 2px;
      }
    }
  }

  .cron-helper {
    .cron-result-preview {
      margin: 20px 0;
      padding: 16px;
      background-color: #f5f7fa;
      border-radius: 4px;

      .label {
        font-size: 12px;
        color: #909399;
        margin-bottom: 8px;
      }

      .cron-code {
        font-family: 'Consolas', monospace;
        font-size: 18px;
        color: #409eff;
      }
    }
  }
}
</style>
