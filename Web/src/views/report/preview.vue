<template>
  <div class="report-preview-container">
    <el-card class="box-card">
      <template #header>
        <div class="clearfix">
          <span>报表预览</span>
          <el-button @click="goBack">返回</el-button>
        </div>
      </template>
      
      <!-- 参数输入区域 -->
      <div class="params-container" v-if="paramList.length > 0">
        <el-form :model="paramValues" label-width="100px">
          <el-row :gutter="20">
            <el-col :span="8" v-for="(param, index) in paramList" :key="index" v-if="param.isQueryCondition">
              <el-form-item :label="param.displayName || param.name">
                <el-input v-model="paramValues[param.name]" v-if="param.controlType === 'input'" placeholder="请输入" />
                <el-select v-model="paramValues[param.name]" v-else-if="param.controlType === 'select'" placeholder="请选择">
                  <el-option
                    v-for="option in param.options.split(';')"
                    :key="option"
                    :label="option"
                    :value="option"
                  />
                </el-select>
                <el-date-picker
                  v-else-if="param.controlType === 'dateRange'"
                  v-model="paramValues[param.name]"
                  type="daterange"
                  range-separator="至"
                  start-placeholder="开始日期"
                  end-placeholder="结束日期"
                  style="width: 100%"
                />
              </el-form-item>
            </el-col>
          </el-row>
          <el-form-item>
            <el-button type="primary" @click="executeReport">执行查询</el-button>
          </el-form-item>
        </el-form>
      </div>
      
      <!-- 报表结果区域 -->
      <div class="result-container">
        <el-table v-loading="loading" :data="reportData" style="width: 100%">
          <el-table-column
            v-for="field in fieldList"
            :key="field.fieldName"
            :prop="field.fieldName"
            :label="field.fieldText || field.fieldName"
            :width="field.width || 'auto'"
            v-if="field.show"
          />
        </el-table>
        
        <div class="pagination-container" v-if="total > 0">
          <el-pagination
            v-model:current-page="queryParams.page"
            v-model:page-size="queryParams.pageSize"
            :page-sizes="[10, 20, 50, 100]"
            layout="total, sizes, prev, pager, next, jumper"
            :total="total"
            @size-change="handleSizeChange"
            @current-change="handleCurrentChange"
          />
        </div>
      </div>
    </el-card>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue';
import { ElMessage } from 'element-plus';
import { getAPI } from '/@/utils/axios-utils';
import { ReportApi } from '/@/api-services/apis/sys-report-api';
import { useRouter, useRoute } from 'vue-router';

const router = useRouter();
const route = useRoute();

// 报表ID
const reportId = ref(Number(route.query.id));

// 报表数据
const reportData = ref<any[]>([]);
const loading = ref(false);
const total = ref(0);

// 分页参数
const queryParams = reactive({
  page: 1,
  pageSize: 10
});

// 字段列表
const fieldList = ref<any[]>([]);

// 参数列表
const paramList = ref<any[]>([]);

// 参数值
const paramValues = reactive({});

// 加载报表详情
const loadReportDetail = async () => {
  if (!reportId.value) return;
  
  loading.value = true;
  try {
    const res = await getAPI(ReportApi).apiSysReportDetailGet({ id: reportId.value });
    const report = res.data.result;
    
    // 解析字段配置
    if (report.fieldConfig) {
      fieldList.value = JSON.parse(report.fieldConfig);
    }
    
    // 解析参数配置
    if (report.paramConfig) {
      paramList.value = JSON.parse(report.paramConfig);
      // 初始化参数值
      paramList.value.forEach((param: any) => {
        if (param.controlType === 'dateRange') {
          paramValues[param.name] = [];
        } else {
          paramValues[param.name] = '';
        }
      });
    }
  } catch (error) {
    ElMessage.error('获取报表详情失败');
  } finally {
    loading.value = false;
  }
};

// 执行报表
const executeReport = async () => {
  if (!reportId.value) return;
  
  loading.value = true;
  try {
    const res = await getAPI(ReportApi).apiSysReportExecutePost({
      id: reportId.value,
      params: paramValues,
      page: queryParams.page,
      pageSize: queryParams.pageSize
    });
    reportData.value = res.data.result?.items ?? [];
    total.value = res.data.result?.total ?? 0;
  } catch (error) {
    ElMessage.error('执行报表失败');
  } finally {
    loading.value = false;
  }
};

// 分页
const handleSizeChange = (size: number) => {
  queryParams.pageSize = size;
  executeReport();
};

const handleCurrentChange = (current: number) => {
  queryParams.page = current;
  executeReport();
};

// 返回
const goBack = () => {
  router.push('/report/design');
};

// 初始化
onMounted(() => {
  loadReportDetail();
});
</script>

<style scoped>
.report-preview-container {
  padding: 20px;
}

.box-card {
  margin-bottom: 20px;
}

.clearfix {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.params-container {
  margin-bottom: 20px;
  padding: 10px;
  border: 1px solid #e4e7ed;
  border-radius: 4px;
}

.result-container {
  margin-top: 20px;
}

.pagination-container {
  margin-top: 20px;
  display: flex;
  justify-content: flex-end;
}
</style>